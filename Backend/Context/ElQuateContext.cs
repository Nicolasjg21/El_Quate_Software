using Microsoft.EntityFrameworkCore;
using ElQuateDePatty.Models;

namespace ElQuateDePatty.Context
{
    public class ElQuateDePattyContext : DbContext
    {
        public ElQuateDePattyContext(DbContextOptions<ElQuateDePattyContext> options) : base(options)
        {
        }

        public DbSet<Auditorias> auditorias { get; set; }
        public DbSet<Categorias> categorias { get; set; }
        public DbSet<Combos> combos { get; set; }
        public DbSet<ComboGrupos> comboGrupos { get; set; }
        public DbSet<ComboOpciones> comboOpciones { get; set; }
        public DbSet<Comprobantes> comprobantes { get; set; }
        public DbSet<Compras> compras { get; set; }
        public DbSet<Cuentas> cuentas { get; set; }
        public DbSet<DetalleCompras> detalleCompras { get; set; }
        public DbSet<DetallePedidos> detallePedidos { get; set; }
        public DbSet<Kardex> kardex { get; set; }
        public DbSet<Mesas> mesas { get; set; }
        public DbSet<MetodosPago> metodosPago { get; set; }
        public DbSet<PedidoCombos> pedidoCombos { get; set; }
        public DbSet<Pedidos> pedidos { get; set; }
        public DbSet<Permisos> permisos { get; set; }
        public DbSet<Productos> productos { get; set; }
        public DbSet<Proveedores> proveedores { get; set; }
        public DbSet<Roles> roles { get; set; }
        public DbSet<RolesPermisos> rolesPermisos { get; set; }
        public DbSet<TipoDocumento> tipoDocumento { get; set; }
        public DbSet<Usuarios> usuarios { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            EntityConfiguration(modelBuilder);
        }

        private void EntityConfiguration(ModelBuilder modelBuilder)
        {
            // =========================================================
            // Auditorias
            // =========================================================

            modelBuilder.Entity<Auditorias>(entity =>
            {
                entity.ToTable("Auditorias");

                entity.HasKey(x => x.idAuditoria);

                entity.Property(x => x.idAuditoria)
                    .HasColumnName("idAuditoria");

                entity.Property(x => x.tabla)
                    .HasColumnName("tabla");

                entity.Property(x => x.accion)
                    .HasColumnName("accion");

                entity.Property(x => x.idUsuario)
                    .HasColumnName("idUsuario");

                entity.Property(x => x.fecha)
                    .HasColumnName("fecha");

                entity.Property(x => x.datosAnteriores)
                    .HasColumnName("datosAnteriores");

                entity.Property(x => x.datosNuevos)
                    .HasColumnName("datosNuevos");

                entity.HasOne(x => x.usuario)
                    .WithMany(x => x.auditorias)
                    .HasForeignKey(x => x.idUsuario)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // Categorias
            // =========================================================

            modelBuilder.Entity<Categorias>(entity =>
            {
                entity.ToTable("Categorias");

                entity.HasKey(x => x.idCategoria);

                entity.Property(x => x.idCategoria)
                    .HasColumnName("idCategoria");

                entity.Property(x => x.nombreCategoria)
                    .HasColumnName("nombreCategoria");
            });


            // =========================================================
            // Proveedores
            // =========================================================

            modelBuilder.Entity<Proveedores>(entity =>
            {
                entity.ToTable("Proveedores");

                entity.HasKey(x => x.idProveedor);

                entity.Property(x => x.idProveedor)
                    .HasColumnName("idProveedor");

                entity.Property(x => x.nombreProveedor)
                    .HasColumnName("nombreProveedor");

                entity.Property(x => x.telefono)
                    .HasColumnName("telefono");

                entity.Property(x => x.direccion)
                    .HasColumnName("direccion");
            });


            // =========================================================
            // Compras
            // =========================================================

            modelBuilder.Entity<Compras>(entity =>
            {
                entity.ToTable("Compras");

                entity.HasKey(x => x.idCompra);

                entity.Property(x => x.idCompra)
                    .HasColumnName("idCompra");

                entity.Property(x => x.idProveedor)
                    .HasColumnName("idProveedor");

                entity.Property(x => x.fecha)
                    .HasColumnName("fecha");

                entity.Property(x => x.total)
                    .HasColumnName("total")
                    .HasPrecision(10, 2);

                entity.HasOne(x => x.proveedor)
                    .WithMany(x => x.compras)
                    .HasForeignKey(x => x.idProveedor)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // Mesas
            // =========================================================

            modelBuilder.Entity<Mesas>(entity =>
            {
                entity.ToTable("Mesas");

                entity.HasKey(x => x.idMesa);

                entity.Property(x => x.idMesa)
                    .HasColumnName("idMesa");

                entity.Property(x => x.numeroMesa)
                    .HasColumnName("numeroMesa");

                entity.Property(x => x.estado)
                    .HasColumnName("estado");
            });


            // =========================================================
            // Cuentas
            // =========================================================

            modelBuilder.Entity<Cuentas>(entity =>
            {
                entity.ToTable("Cuentas");

                entity.HasKey(x => x.idCuenta);

                entity.Property(x => x.idCuenta)
                    .HasColumnName("idCuenta");

                entity.Property(x => x.idMesa)
                    .HasColumnName("idMesa");

                entity.Property(x => x.estado)
                    .HasColumnName("estado");

                entity.Property(x => x.fechaApertura)
                    .HasColumnName("fechaApertura");

                entity.Property(x => x.fechaCierre)
                    .HasColumnName("fechaCierre");

                entity.Property(x => x.total)
                    .HasColumnName("total")
                    .HasPrecision(10, 2);

                entity.HasOne(x => x.mesa)
                    .WithMany(x => x.cuentas)
                    .HasForeignKey(x => x.idMesa)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // MetodosPago
            // =========================================================

            modelBuilder.Entity<MetodosPago>(entity =>
            {
                entity.ToTable("MetodosPago");

                entity.HasKey(x => x.idMetodo);

                entity.Property(x => x.idMetodo)
                    .HasColumnName("idMetodo");

                entity.Property(x => x.nombreMetodo)
                    .HasColumnName("nombreMetodo");
            });


            // =========================================================
            // Comprobantes
            // =========================================================

            modelBuilder.Entity<Comprobantes>(entity =>
            {
                entity.ToTable("Comprobantes");

                entity.HasKey(x => x.idComprobante);

                entity.Property(x => x.idComprobante)
                    .HasColumnName("idComprobante");

                entity.Property(x => x.idCuenta)
                    .HasColumnName("idCuenta");

                entity.Property(x => x.fecha)
                    .HasColumnName("fecha");

                entity.Property(x => x.total)
                    .HasColumnName("total")
                    .HasPrecision(10, 2);

                entity.Property(x => x.idMetodo)
                    .HasColumnName("idMetodo");

                entity.Property(x => x.baseGravable)
                    .HasColumnName("baseGravable")
                    .HasPrecision(10, 2);

                entity.Property(x => x.impuesto)
                    .HasColumnName("impuesto")
                    .HasPrecision(10, 2);

                entity.Property(x => x.tasaImpuesto)
                    .HasColumnName("tasaImpuesto")
                    .HasPrecision(5, 4);

                // Una cuenta se cobra una sola vez: la base rechaza un segundo comprobante (script 006).
                entity.HasIndex(x => x.idCuenta)
                    .IsUnique()
                    .HasDatabaseName("UX_Comprobantes_idCuenta");

                entity.HasOne(x => x.cuenta)
                    .WithMany(x => x.comprobantes)
                    .HasForeignKey(x => x.idCuenta)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.metodoPago)
                    .WithMany(x => x.comprobantes)
                    .HasForeignKey(x => x.idMetodo)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // DetalleCompras
            // =========================================================

            modelBuilder.Entity<DetalleCompras>(entity =>
            {
                entity.ToTable("DetalleCompras");

                entity.HasKey(x => x.idDetalleCompra);

                entity.Property(x => x.idDetalleCompra)
                    .HasColumnName("idDetalleCompra");

                entity.Property(x => x.idCompra)
                    .HasColumnName("idCompra");

                entity.Property(x => x.idProducto)
                    .HasColumnName("idProducto");

                entity.Property(x => x.cantidad)
                    .HasColumnName("cantidad");

                entity.Property(x => x.precioCompra)
                    .HasColumnName("precioCompra")
                    .HasPrecision(10, 2);

                entity.HasOne(x => x.compra)
                    .WithMany(x => x.detalles)
                    .HasForeignKey(x => x.idCompra)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.producto)
                    .WithMany(x => x.detallesCompras)
                    .HasForeignKey(x => x.idProducto)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // Pedidos
            // =========================================================

            modelBuilder.Entity<Pedidos>(entity =>
            {
                entity.ToTable("Pedidos");

                entity.HasKey(x => x.idPedido);

                entity.Property(x => x.idPedido)
                    .HasColumnName("idPedido");

                entity.Property(x => x.idCuenta)
                    .HasColumnName("idCuenta");

                entity.Property(x => x.idUsuario)
                    .HasColumnName("idUsuario");

                entity.Property(x => x.fecha)
                    .HasColumnName("fecha");

                entity.Property(x => x.estadoPedido)
                    .HasColumnName("estadoPedido");

                entity.HasOne(x => x.cuenta)
                    .WithMany(x => x.pedidos)
                    .HasForeignKey(x => x.idCuenta)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.usuario)
                    .WithMany(x => x.pedidos)
                    .HasForeignKey(x => x.idUsuario)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // DetallePedidos
            // =========================================================

            modelBuilder.Entity<DetallePedidos>(entity =>
            {
                entity.ToTable("DetallePedidos");

                entity.HasKey(x => x.idDetalle);

                entity.Property(x => x.idDetalle)
                    .HasColumnName("idDetalle");

                entity.Property(x => x.idPedido)
                    .HasColumnName("idPedido");

                entity.Property(x => x.idProducto)
                    .HasColumnName("idProducto");

                entity.Property(x => x.cantidad)
                    .HasColumnName("cantidad");

                entity.Property(x => x.precioUnitario)
                    .HasColumnName("precioUnitario")
                    .HasPrecision(10, 2);

                entity.HasOne(x => x.pedido)
                    .WithMany(x => x.detalles)
                    .HasForeignKey(x => x.idPedido)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.producto)
                    .WithMany(x => x.detallesPedidos)
                    .HasForeignKey(x => x.idProducto)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.Property(x => x.idPedidoCombo)
                    .HasColumnName("idPedidoCombo");

                entity.HasOne(x => x.pedidoCombo)
                    .WithMany(x => x.lineas)
                    .HasForeignKey(x => x.idPedidoCombo)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // Combos (script 007)
            // =========================================================

            modelBuilder.Entity<Combos>(entity =>
            {
                entity.ToTable("Combos");
                entity.HasKey(x => x.idCombo);
                entity.Property(x => x.idCombo).HasColumnName("idCombo");
                entity.Property(x => x.nombreCombo).HasColumnName("nombreCombo").HasMaxLength(150);
                entity.Property(x => x.precioVenta).HasColumnName("precioVenta").HasPrecision(10, 2);
                entity.Property(x => x.estado).HasColumnName("estado");
                entity.HasIndex(x => x.nombreCombo).IsUnique().HasDatabaseName("UX_Combos_nombreCombo");
            });

            modelBuilder.Entity<ComboGrupos>(entity =>
            {
                entity.ToTable("ComboGrupos");
                entity.HasKey(x => x.idGrupo);
                entity.Property(x => x.idGrupo).HasColumnName("idGrupo");
                entity.Property(x => x.idCombo).HasColumnName("idCombo");
                entity.Property(x => x.nombreGrupo).HasColumnName("nombreGrupo").HasMaxLength(60);
                entity.Property(x => x.cantidad).HasColumnName("cantidad");
                entity.Property(x => x.permiteMezcla).HasColumnName("permiteMezcla");
                entity.Property(x => x.orden).HasColumnName("orden");
                entity.HasIndex(x => new { x.idCombo, x.nombreGrupo }).IsUnique().HasDatabaseName("UX_ComboGrupos_combo_nombre");

                entity.HasOne(x => x.combo)
                    .WithMany(x => x.grupos)
                    .HasForeignKey(x => x.idCombo)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<ComboOpciones>(entity =>
            {
                entity.ToTable("ComboOpciones");
                entity.HasKey(x => new { x.idGrupo, x.idProducto });
                entity.Property(x => x.idGrupo).HasColumnName("idGrupo");
                entity.Property(x => x.idProducto).HasColumnName("idProducto");

                entity.HasOne(x => x.grupo)
                    .WithMany(x => x.opciones)
                    .HasForeignKey(x => x.idGrupo)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.producto)
                    .WithMany()
                    .HasForeignKey(x => x.idProducto)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<PedidoCombos>(entity =>
            {
                entity.ToTable("PedidoCombos");
                entity.HasKey(x => x.idPedidoCombo);
                entity.Property(x => x.idPedidoCombo).HasColumnName("idPedidoCombo");
                entity.Property(x => x.idPedido).HasColumnName("idPedido");
                entity.Property(x => x.idCombo).HasColumnName("idCombo");
                entity.Property(x => x.nombreCombo).HasColumnName("nombreCombo").HasMaxLength(150);
                entity.Property(x => x.precioCombo).HasColumnName("precioCombo").HasPrecision(10, 2);
                entity.Property(x => x.fecha).HasColumnName("fecha");

                entity.HasOne(x => x.pedido)
                    .WithMany()
                    .HasForeignKey(x => x.idPedido)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.combo)
                    .WithMany()
                    .HasForeignKey(x => x.idCombo)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // Productos
            // =========================================================

            modelBuilder.Entity<Productos>(entity =>
            {
                entity.ToTable("Productos");

                entity.HasKey(x => x.idProducto);

                entity.Property(x => x.idProducto)
                    .HasColumnName("idProducto");

                entity.Property(x => x.nombreProducto)
                    .HasColumnName("nombreProducto");

                entity.Property(x => x.precioVenta)
                    .HasColumnName("precioVenta")
                    .HasPrecision(10, 2);

                entity.Property(x => x.cantidadMinima)
                    .HasColumnName("cantidadMinima");

                entity.Property(x => x.estado)
                    .HasColumnName("estado");

                entity.Property(x => x.idCategoria)
                    .HasColumnName("idCategoria");

                entity.HasOne(x => x.categoria)
                    .WithMany(x => x.productos)
                    .HasForeignKey(x => x.idCategoria)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // Kardex
            // =========================================================

            modelBuilder.Entity<Kardex>(entity =>
            {
                entity.ToTable("Kardex");

                entity.HasKey(x => x.idMovimiento);

                entity.Property(x => x.idMovimiento)
                    .HasColumnName("idMovimiento");

                entity.Property(x => x.idProducto)
                    .HasColumnName("idProducto");

                entity.Property(x => x.tipoMovimiento)
                    .HasColumnName("tipoMovimiento");

                entity.Property(x => x.cantidad)
                    .HasColumnName("cantidad");

                entity.Property(x => x.stockAnterior)
                    .HasColumnName("stockAnterior");

                entity.Property(x => x.stockNuevo)
                    .HasColumnName("stockNuevo");

                entity.Property(x => x.motivo)
                    .HasColumnName("motivo");

                entity.Property(x => x.fecha)
                    .HasColumnName("fecha");

                entity.Property(x => x.idUsuario)
                    .HasColumnName("idUsuario");

                // Creadas por Backend/Database/005_costo_promedio.sql
                entity.Property(x => x.costoUnitario)
                    .HasColumnName("costoUnitario");

                entity.Property(x => x.costoPromedio)
                    .HasColumnName("costoPromedio");

                entity.HasOne(x => x.producto)
                    .WithMany(x => x.movimientosKardex)
                    .HasForeignKey(x => x.idProducto)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.usuario)
                    .WithMany(x => x.movimientosKardex)
                    .HasForeignKey(x => x.idUsuario)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // Roles
            // =========================================================

            modelBuilder.Entity<Roles>(entity =>
            {
                entity.ToTable("Roles");

                entity.HasKey(x => x.idRol);

                entity.Property(x => x.idRol)
                    .HasColumnName("idRol");

                entity.Property(x => x.nombreRol)
                    .HasColumnName("nombreRol");
            });


            // =========================================================
            // Permisos
            // =========================================================

            modelBuilder.Entity<Permisos>(entity =>
            {
                entity.ToTable("Permisos");

                entity.HasKey(x => x.idPermiso);

                entity.Property(x => x.idPermiso)
                    .HasColumnName("idPermiso");

                entity.Property(x => x.nombrePermiso)
                    .HasColumnName("nombrePermiso");
            });


            // =========================================================
            // RolesPermisos
            // PK COMPUESTA: idRol + idPermiso
            // =========================================================

            modelBuilder.Entity<RolesPermisos>(entity =>
            {
                entity.ToTable("RolesPermisos");

                entity.HasKey(x => new
                {
                    x.idRol,
                    x.idPermiso
                });

                entity.Property(x => x.idRol)
                    .HasColumnName("idRol");

                entity.Property(x => x.idPermiso)
                    .HasColumnName("idPermiso");

                entity.HasOne(x => x.rol)
                    .WithMany(x => x.rolesPermisos)
                    .HasForeignKey(x => x.idRol)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.permiso)
                    .WithMany(x => x.rolesPermisos)
                    .HasForeignKey(x => x.idPermiso)
                    .OnDelete(DeleteBehavior.NoAction);
            });


            // =========================================================
            // TipoDocumento
            // =========================================================

            modelBuilder.Entity<TipoDocumento>(entity =>
            {
                entity.ToTable("TipoDocumento");

                entity.HasKey(x => x.idTipoDocumento);

                entity.Property(x => x.idTipoDocumento)
                    .HasColumnName("idTipoDocumento");

                entity.Property(x => x.nombreTipo)
                    .HasColumnName("nombreTipo");
            });


            // =========================================================
            // Usuarios
            // =========================================================

            modelBuilder.Entity<Usuarios>(entity =>
            {
                entity.ToTable("Usuarios");

                entity.HasKey(x => x.idUsuario);

                entity.Property(x => x.idUsuario)
                    .HasColumnName("idUsuario");

                entity.Property(x => x.nombres)
                    .HasColumnName("nombres");

                entity.Property(x => x.apellidos)
                    .HasColumnName("apellidos");

                entity.Property(x => x.documento)
                    .HasColumnName("documento");

                entity.Property(x => x.idTipoDocumento)
                    .HasColumnName("idTipoDocumento");

                entity.Property(x => x.telefono)
                    .HasColumnName("telefono");

                entity.Property(x => x.passwordHash)
                    .HasColumnName("passwordHash");

                entity.Property(x => x.estado)
                    .HasColumnName("estado");

                entity.Property(x => x.idRol)
                    .HasColumnName("idRol");

                entity.Property(x => x.email)
                    .HasColumnName("email");

                entity.Property(x => x.debeCambiarPassword)
                    .HasColumnName("debeCambiarPassword");

                entity.Property(x => x.passwordTemporalExpira)
                    .HasColumnName("passwordTemporalExpira");

                // Creado en la base por Backend/Database/004_usuarios_fase2.sql
                entity.HasIndex(x => x.email)
                    .IsUnique()
                    .HasDatabaseName("UX_Usuarios_email");

                entity.HasOne(x => x.tipoDocumento)
                    .WithMany(x => x.usuarios)
                    .HasForeignKey(x => x.idTipoDocumento)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(x => x.rol)
                    .WithMany(x => x.usuarios)
                    .HasForeignKey(x => x.idRol)
                    .OnDelete(DeleteBehavior.NoAction);
            });
        }

        public async Task<bool> BoolAsync()
        {
            return await SaveChangesAsync() > 0;
        }
    }
}