using SQLite;

namespace PoliBurger
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection _database;

        public async Task InitializeAsync()
        {
            if (_database is not null)
                return;

            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "poliburguer.db");
            _database = new SQLiteAsyncConnection(dbPath);

            await _database.CreateTableAsync<Producto>();
            var columnas = await _database.GetTableInfoAsync("Facturas");

            if (columnas.Count > 0 &&
                !columnas.Any(c => c.Name == "Descuento"))
            {
                await _database.ExecuteAsync(
                    "ALTER TABLE Facturas ADD COLUMN Descuento " +
                    "DECIMAL NOT NULL DEFAULT 0"
                );
            }
            await _database.CreateTableAsync<Factura>();
            await _database.CreateTableAsync<DetalleFactura>();

            await SeedDataAsync();
        }

        private async Task SeedDataAsync()
        {
            var productos = new List<Producto>
    {
        new Producto
        {
            Nombre = "Hamburguesa Clásica",
            Precio = 3.50m,
            Descripcion = "Carne, lechuga y tomate",
            Stock = 100
        },
        new Producto
        {
            Nombre = "Hamburguesa con Queso",
            Precio = 4.25m,
            Descripcion = "Carne y queso cheddar",
            Stock = 80
        },
        new Producto
        {
            Nombre = "Doble Carne",
            Precio = 6.50m,
            Descripcion = "Dos carnes y doble queso",
            Stock = 50
        },
        new Producto
        {
            Nombre = "Papas Fritas",
            Precio = 1.75m,
            Descripcion = "Porción mediana",
            Stock = 120
        },
        new Producto
        {
            Nombre = "Gaseosa",
            Precio = 1.00m,
            Descripcion = "Vaso de 400 ml",
            Stock = 60
        },
        new Producto
        {
            Nombre = "Aros de cebolla",
            Precio = 2.50m,
            Descripcion = "Porción mediana",
            Stock = 70
        },
        new Producto
        {
            Nombre = "Batido",
            Precio = 3.00m,
            Descripcion = "Vaso de 400 ml",
            Stock = 50
        }
    };

            foreach (var producto in productos)
            {
                var nombre = producto.Nombre;

                var existe = await _database.Table<Producto>()
                    .Where(p => p.Nombre == nombre)
                    .CountAsync();

                if (existe == 0)
                {
                    await _database.InsertAsync(producto);
                }
            }
        }

        public async Task<List<Producto>> GetProductosAsync()
        {
            await InitializeAsync();
            return await _database.Table<Producto>().ToListAsync();
        }

        public async Task<int> SaveFacturaAsync(Factura factura, List<Producto> productos)
        {
            await InitializeAsync();
            await _database.InsertAsync(factura);

            var facturaId = factura.Id;

            foreach (var producto in productos.Where(m => m.Cantidad > 0))
            {
                var detalle = new DetalleFactura
                {
                    FacturaId = facturaId,
                    ProductoId = producto.Id,
                    NombreProducto = producto.Nombre,
                    Precio = producto.Precio,
                    Cantidad = producto.Cantidad,
                    Subtotal = producto.Subtotal
                };
                await _database.InsertAsync(detalle);
            }
            return facturaId;
        }

        public async Task<List<DetalleFactura>> GetDetalleFacturaAsync(int facturaId)
        {
            await InitializeAsync();
            return await _database.Table<DetalleFactura>()
                .Where(d => d.FacturaId == facturaId)
                .ToListAsync();
        }
    }
}