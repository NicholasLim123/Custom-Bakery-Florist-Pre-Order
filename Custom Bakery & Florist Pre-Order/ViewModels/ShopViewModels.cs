using System.ComponentModel.DataAnnotations;
using Custom_Bakery___Florist_Pre_Order.Models;
namespace Custom_Bakery___Florist_Pre_Order.ViewModels;
public class CartLine
{
    public int ProductID { get; set; }
    [Range(1,99)] public int Quantity { get; set; } = 1;
    public List<int> OptionIDs { get; set; } = [];
}
public class CheckoutModel
{
    [Required] public DateOnly DeliveryDate { get; set; }
    [Range(1,int.MaxValue)] public int TimeSlotID { get; set; }
    [Required, StringLength(300)] public string DeliveryAddress { get; set; } = "";
    [Required, StringLength(30), Phone] public string Phone { get; set; } = "";
    [StringLength(500)] public string? Notes { get; set; }
    public Guid SubmissionID { get; set; }
}
public record PricedLine(CartLine Selection, Product Product, List<ProductOption> Options)
{
    public decimal UnitPrice => Product.Price + Options.Sum(o => o.Price);
    public decimal Total => UnitPrice * Selection.Quantity;
}
public record CustomizeModel(Product Product, List<ProductOptionGroup> Groups, CartLine Selection);
public record CartModel(List<PricedLine> Lines)
{
    public decimal Total => Lines.Sum(l => l.Total);
}
public record CheckoutPage(CartModel Cart, CheckoutModel Form, List<DeliverySlotViewModel> Slots);
