using System.ComponentModel.DataAnnotations;

namespace PortfolioOrderApp.Helpers
{
    public enum AssetType
    {
        [Display(Name = "Acción")]
        Accion = 1,

        [Display(Name = "Bono")]
        Bono = 2,

        [Display(Name = "ETF")]
        ETF = 3
    }

    public enum OrderSide
    {
        [Display(Name = "Compra")]
        Compra = 1,

        [Display(Name = "Venta")]
        Venta = 2
    }

    public enum DepositStatus
    {
        [Display(Name = "Pendiente de validación")]
        PendienteValidacion = 1,

        [Display(Name = "Aprobado")]
        Aprobado = 2,

        [Display(Name = "Rechazado")]
        Rechazado = 3
    }
}