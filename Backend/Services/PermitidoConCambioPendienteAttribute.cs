namespace ElQuateDePatty.Services
{
    /// <summary>Marca las acciones que un usuario con contraseña temporal puede usar antes de cambiarla.</summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class PermitidoConCambioPendienteAttribute : Attribute
    {
        public const string codigoError = "CAMBIO_PASSWORD_OBLIGATORIO";
    }
}
