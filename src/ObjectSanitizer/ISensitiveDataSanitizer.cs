namespace ObjectSanitizer
{
    /// <summary>
    /// Provides functionality to sanitize objects by masking or resetting properties
    /// marked with <see cref="SensitiveAttribute"/>.
    /// </summary>
    public interface ISensitiveDataSanitizer
    {
        /// <summary>
        /// Sanitizes an object by masking or resetting the values of properties marked as sensitive.
        /// The operation is recursive and will sanitize nested objects, dictionaries, and collections.
        /// </summary>
        /// <param name="obj">The object to sanitize. Can be null.</param>
        /// <param name="mask">The mask string used for sensitive string properties.</param>
        /// <returns>A sanitized copy of the object, the original object if no sensitive data exists, or null if <paramref name="obj"/> is null.</returns>
        object Sanitize(object obj, string mask = "****");
    }
}
