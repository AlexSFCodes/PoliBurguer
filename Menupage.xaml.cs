using System.Collections.ObjectModel;

namespace PoliBurger;

public partial class MenuPage : ContentPage
{
    private ObservableCollection<Producto> _productos;
    private readonly DatabaseService _databaseService;

    public MenuPage()
    {
        InitializeComponent();
        _databaseService = new DatabaseService();
        _productos = new ObservableCollection<Producto>();
        ProductosCollectionView.ItemsSource = _productos;
        LoadProductos();
    }

    private async void LoadProductos()
    {
        var productos = await _databaseService.GetProductosAsync();
        _productos.Clear();
        foreach (var producto in productos)
        {
            producto.PropertyChanged += OnProductoPropertyChanged;
            _productos.Add(producto);
        }
    }

    private void OnProductoPropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Producto.Subtotal))
            UpdateTotal();
    }

    private void OnIncrementClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Producto producto)
            producto.Cantidad++;
    }

    private void OnDecrementClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Producto producto)
            if (producto.Cantidad > 0)
                producto.Cantidad--;
    }

    private void UpdateTotal()
    {
        var total = _productos.Sum(m => m.Subtotal);
        lblTotal.Text = $"Total: ${total:F2}";
    }

    private async void OnGenerarFacturaClicked(object sender, EventArgs e)
    {
        var productosSeleccionados = _productos.Where(m => m.Cantidad > 0).ToList();

        if (!productosSeleccionados.Any())
        {
            await DisplayAlert("Error", "Seleccione al menos un producto", "OK");
            return;
        }

        var factura = new Factura
        {
            NumeroFactura = $"FAC-{DateTime.Now:yyyyMMddHHmmss}",
            Fecha = DateTime.Now,
            Subtotal = productosSeleccionados.Sum(m => m.Subtotal),
        };

        factura.Descuento =
            chkDescuento.IsChecked && factura.Subtotal > 50m
            ? Math.Round(factura.Subtotal * 0.05m, 2,
                MidpointRounding.AwayFromZero)
            : 0m;

        decimal baseImponible =
            factura.Subtotal - factura.Descuento;

        factura.Impuesto = Math.Round(
            baseImponible * 0.15m, 2,
            MidpointRounding.AwayFromZero
        );

        factura.Total = baseImponible + factura.Impuesto;

        var facturaId = await _databaseService.SaveFacturaAsync(factura, productosSeleccionados);
        factura.Id = facturaId;

        await Navigation.PushAsync(new FacturaPage(factura));
    }
}