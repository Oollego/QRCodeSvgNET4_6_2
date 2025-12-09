namespace QRCodeSvgNET4_6_2.Models
{
    public class SvgQrModel
    {
        public string QrText { get; set; } = "https://unil.ink//";

        public int PixelPerModule { get; set; } = 10;

        public QrGradient QrGradient { get; set; } = null;

        public string BackgroundColor { get; set; } = "#000000";

        public string QrCodeColor { get; set; } = "#333333";

        public QrLogo QrLogo { get; set; } = null;

        public QrText BottomText { get; set; } = null;
    }
}
