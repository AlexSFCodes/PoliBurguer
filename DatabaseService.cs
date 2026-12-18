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
            await _database.CreateTableAsync<Factura>();
            await _database.CreateTableAsync<DetalleFactura>();

            await SeedDataAsync();
        }

        private async Task SeedDataAsync()
        {
            var count = await _database.Table<Producto>().CountAsync();
            if (count == 0)
            {
                var productos = new List<Producto>
                {
                    new Producto { Nombre = "Hamburguesa Clásica", Precio = 3.50m, Descripcion = "Carne, lechuga y tomate", Stock = 100 },
                    new Producto { Nombre = "Hamburguesa con Queso", Precio = 4.25m, Descripcion = "Carne y queso cheddar", Stock = 80 },
                    new Producto { Nombre = "Doble Carne", Precio = 6.50m, Descripcion = "Dos carnes y doble queso", Stock = 50 },
                    new Producto { Nombre = "Papas Fritas", Precio = 1.75m, Descripcion = "Porción mediana", Stock = 120 },
                    new Producto { Nombre = "Gaseosa", Precio = 1.00m, Descripcion = "Vaso de 400 ml", Stock = 60 }
                };
                await _database.InsertAllAsync(productos);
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