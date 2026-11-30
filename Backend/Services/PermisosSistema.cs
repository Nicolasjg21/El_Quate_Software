namespace ElQuateDePatty.Services
{
    /// <summary>Nombres de permisos que deben existir en la tabla Permisos y asignarse a los roles mediante RolesPermisos.</summary>
    public static class PermisosSistema
    {
        public const string usuariosGestionar = "usuarios.gestionar";

        public const string seguridadGestionar = "seguridad.gestionar";

        public const string kardexModificar = "kardex.modificar";

        public const string auditoriasConsultar = "auditorias.consultar";

        public const string auditoriasModificar = "auditorias.modificar";

        /// <summary>Administración de inventario y compras.</summary>
        public const string inventarioGestionar = "inventario.gestionar";

        /// <summary>Cobrar cuentas (emitir comprobantes) y administrar los métodos de pago.</summary>
        public const string cobrosGestionar = "cobros.gestionar";

        /// <summary>Crear, eliminar, renumerar, retirar y reactivar mesas.</summary>
        public const string mesasGestionar = "mesas.gestionar";

        /// <summary>Crear combos, editar su nombre y precio, y activarlos o desactivarlos.</summary>
        public const string combosGestionar = "combos.gestionar";
    }
}