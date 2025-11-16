using System;

namespace ObjectSanitizer
{
    /// <summary>
    /// Indica que a propriedade marcada contém dados sensíveis
    /// que devem ser mascarados ao gerar logs, auditorias ou
    /// sanitizações de objetos para evitar exposição de informações confidenciais.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class SensitiveAttribute : Attribute { }
}
