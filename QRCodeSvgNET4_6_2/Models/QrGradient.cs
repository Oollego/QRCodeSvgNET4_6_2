namespace QRCodeSvgNET4_6_2.Models
{
    public class QrGradient
    {
        public string ColorStart { get; set; } = "#000000";

        public string ColorEnd { get; set; } = "#333333";

        public string Direction { get; set; } = "horizontal";

        public bool IsLogoInverted { get; set; } = false;
    }
}
