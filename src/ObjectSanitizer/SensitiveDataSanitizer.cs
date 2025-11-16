using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ObjectSanitizer
{
    public sealed class SensitiveDataSanitizer : ISensitiveDataSanitizer
    {
        public object Sanitize(object obj, string mask = "****")
        {
            if (obj == null)
                return null;

            var type = obj.GetType();

            // Simple types are considered safe, so return the original value.
            if (type.IsPrimitive || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime) || type == typeof(Guid))
                return obj;

            // Special-case dictionary handling.
            if (obj is IDictionary dictionary)
                return SanitizeDictionary(dictionary, mask);

            // Special-case collection handling.
            if (obj is IEnumerable enumerable && !(obj is string))
                return SanitizeCollection(enumerable, mask);

            // If the object contains no sensitive data, return it untouched.
            if (!HasSensitiveData(obj))
                return obj;

            // Create a new instance to avoid mutating the original object.
            var instance = Activator.CreateInstance(type);
            if (instance == null)
                return obj; // Should rarely happen, but protects against missing default constructors.

            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var property in properties)
            {
                var value = property.GetValue(obj);

                // If property has [Sensitive], sanitize accordingly; otherwise recurse normally.
                var sanitizedValue = property.GetCustomAttribute<SensitiveAttribute>() != null
                    ? SanitizePropertyValue(property, value, mask)
                    : Sanitize(value, mask);

                property.SetValue(instance, sanitizedValue);
            }

            return instance;
        }

        /// <summary>
        /// Determines whether an object contains any sensitive data by scanning for properties
        /// marked with <see cref="SensitiveAttribute"/> or nested sensitive objects/collections.
        /// </summary>
        /// <param name="obj">The object to inspect.</param>
        /// <returns>True if sensitive data is present; otherwise false.</returns>
        private static bool HasSensitiveData(object obj)
        {
            if (obj == null)
                return false;

            var type = obj.GetType();

            if (IsSimpleType(type))
                return false;

            if (obj is IDictionary dictionary)
                return CheckDictionaryForSensitiveData(dictionary);

            if (obj is IEnumerable enumerable && !(obj is string))
                return CheckEnumerableForSensitiveData(enumerable);

            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            foreach (var property in properties)
            {
                // If the property itself is marked sensitive, we can stop immediately.
                if (property.GetCustomAttribute<SensitiveAttribute>() != null)
                    return true;

                // Recursively check nested objects.
                if (HasSensitiveData(property.GetValue(obj)))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Determines whether a type is considered a simple, non-recursive value (string, primitive, DateTime, Guid, decimal).
        /// </summary>
        private static bool IsSimpleType(Type type) =>
            type.IsPrimitive
                || type == typeof(string)
                || type == typeof(decimal)
                || type == typeof(DateTime)
                || type == typeof(Guid);

        /// <summary>
        /// Checks whether a dictionary contains any sensitive data in its values.
        /// </summary>
        private static bool CheckDictionaryForSensitiveData(IDictionary dictionary) =>
            dictionary.Values.Cast<object>().Any(HasSensitiveData);

        /// <summary>
        /// Checks whether an enumerable contains any sensitive data in its items.
        /// </summary>
        private static bool CheckEnumerableForSensitiveData(IEnumerable enumerable) =>
            enumerable.Cast<object>().Any(HasSensitiveData);

        /// <summary>
        /// Sanitizes a non-array collection by recursively sanitizing each item.
        /// If the collection contains no sensitive data, the original object is returned.
        /// </summary>
        /// <param name="enumerable">The collection to sanitize.</param>
        /// <param name="mask">The mask string for string values.</param>
        /// <returns>A sanitized collection instance, or the original if no sanitization was required.</returns>
        private object SanitizeCollection(IEnumerable enumerable, string mask)
        {
            var collectionType = enumerable.GetType();

            if (!HasSensitiveData(enumerable))
                return enumerable;

            // If the collection is an array, it must be sanitized via array logic.
            if (collectionType.IsArray)
                return SanitizeArray((Array)enumerable, mask);

            // WARNING: This assumes the collection type has a default constructor and implements IList.
            // Some collection types (e.g., IEnumerable<T> without a concrete type) cannot be instantiated this way.
            var sanitizedCollection = (IList)Activator.CreateInstance(collectionType);

            foreach (var item in enumerable)
            {
                var sanitizedItem = Sanitize(item, mask);
                if (sanitizedItem != null)
                {
                    sanitizedCollection.Add(sanitizedItem);
                }
            }

            return sanitizedCollection;
        }

        /// <summary>
        /// Sanitizes an array by creating a new array and sanitizing each element.
        /// </summary>
        /// <param name="array">The array to sanitize.</param>
        /// <param name="mask">The mask string.</param>
        /// <returns>A new sanitized array.</returns>
        private Array SanitizeArray(Array array, string mask)
        {
            var elementType = array.GetType().GetElementType();
            var sanitizedArray = Array.CreateInstance(elementType, array.Length);

            for (int i = 0; i < array.Length; i++)
            {
                var item = array.GetValue(i);
                var sanitizedItem = Sanitize(item, mask);
                sanitizedArray.SetValue(sanitizedItem, i);
            }

            return sanitizedArray;
        }

        /// <summary>
        /// Sanitizes a dictionary by creating a new dictionary of the same type
        /// and sanitizing all values recursively.
        /// </summary>
        /// <param name="dictionary">The dictionary to sanitize.</param>
        /// <param name="mask">The mask string.</param>
        /// <returns>A sanitized dictionary, or the original if no sensitive data exists.</returns>
        private object SanitizeDictionary(IDictionary dictionary, string mask)
        {
            if (!HasSensitiveData(dictionary))
                return dictionary;

            var dictionaryType = dictionary.GetType();
            // WARNING: This also assumes the dictionary type has a default constructor.
            var sanitizedDictionary = (IDictionary)Activator.CreateInstance(dictionaryType);

            foreach (DictionaryEntry entry in dictionary)
            {
                var sanitizedValue = Sanitize(entry.Value, mask);
                sanitizedDictionary.Add(entry.Key, sanitizedValue);
            }

            return sanitizedDictionary;
        }

        /// <summary>
        /// Sanitizes a property value that is marked with <see cref="SensitiveAttribute"/>.
        /// Behavior depends on the property's type:
        /// - string: returns the mask
        /// - Guid: returns Guid.Empty
        /// - value types: returns default(T)
        /// - DateTime: returns default(DateTime)
        /// - collections: creates an empty instance
        /// - dictionaries: creates an empty instance
        /// - other reference types: recursively sanitizes the object
        /// </summary>
        /// <param name="property">The property metadata.</param>
        /// <param name="value">The original property value.</param>
        /// <param name="mask">The mask to use for string properties.</param>
        /// <returns>The sanitized value.</returns>
        private object SanitizePropertyValue(PropertyInfo property, object value, string mask)
        {
            var propertyType = property.PropertyType;

            if (propertyType == typeof(string))
            {
                return mask;
            }
            else if (propertyType == typeof(Guid))
            {
                return Guid.Empty;
            }
            else if (propertyType.IsValueType || propertyType.IsPrimitive)
            {
                return Activator.CreateInstance(propertyType);
            }
            else if (propertyType == typeof(DateTime))
            {
                return default(DateTime);
            }
            else if (typeof(IEnumerable).IsAssignableFrom(propertyType))
            {
                // WARNING: If the collection type is abstract or interface (e.g., IEnumerable<T>), Activator.CreateInstance will fail.
                return SanitizeEnumerable(propertyType);
            }
            else if (propertyType == typeof(IDictionary)
                     || propertyType.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDictionary<,>)))
            {
                return Activator.CreateInstance(propertyType);
            }
            else
            {
                // For complex reference types, recursively sanitize the instance.
                return Sanitize(value, mask);
            }
        }

        /// <summary>
        /// Returns an empty collection instance of the specified type,
        /// or an empty array if the type is an array.
        /// </summary>
        /// <param name="collectionType">The collection type to instantiate.</param>
        /// <returns>An empty collection of the given type.</returns>
        private static object SanitizeEnumerable(Type collectionType)
        {
            if (collectionType.IsArray)
                return Array.CreateInstance(collectionType.GetElementType(), 0);

            // NOTE: This assumes a default constructor exists. Interfaces and abstract types will fail.
            return Activator.CreateInstance(collectionType);
        }
    }
}
