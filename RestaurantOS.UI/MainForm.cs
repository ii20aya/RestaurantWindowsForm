
using RestaurantOS.Services.Interfaces;

namespace RestaurantOS;

public partial class MainForm : Form
{
    //  Injected Services 
    private readonly ICategoryService    _categoryService;
    private readonly IProductService     _productService;
    private readonly IInventoryService   _inventoryService;
    private readonly IUserService        _userService;
    private readonly IOrderService       _orderService;
    private readonly IOrderItemService   _orderItemService;
    private readonly IPaymentService     _paymentService;
    private readonly IDailyReportService _dailyReportService;

    public MainForm(
        ICategoryService    categoryService,
        IProductService     productService,
        IInventoryService   inventoryService,
        IUserService        userService,
        IOrderService       orderService,
        IOrderItemService   orderItemService,
        IPaymentService     paymentService,
        IDailyReportService dailyReportService)
    {
        _categoryService    = categoryService;
        _productService     = productService;
        _inventoryService   = inventoryService;
        _userService        = userService;
        _orderService       = orderService;
        _orderItemService   = orderItemService;
        _paymentService     = paymentService;
        _dailyReportService = dailyReportService;

        InitializeComponent();
    }

    private void InitializeComponent()
    {
        this.Text            = "RestaurantOS";
        this.Size            = new System.Drawing.Size(1200, 800);
        this.StartPosition   = FormStartPosition.CenterScreen;
        this.BackColor       = System.Drawing.Color.FromArgb(30, 30, 30);

        var label = new Label
        {
            Text      = "🍽 RestaurantOS !",
            ForeColor = System.Drawing.Color.White,
            Font      = new System.Drawing.Font("Segoe UI", 20, System.Drawing.FontStyle.Bold),
            AutoSize  = true,
            Location  = new System.Drawing.Point(400, 350)
        };

        this.Controls.Add(label);
    }
}
