using QRCoder;
using QRCodeSvgNET4_6_2.Models;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace QRCodeSvgNET4_6_2.Services
{
    public class QrCodeService
    {
        public static byte[] RenderCustomQr(SvgQrModel model)
        {
            if (model == null)
            {
                return new byte[0];
            }

            QRCodeGenerator gen = new QRCodeGenerator();

            QRCodeData data = gen.CreateQrCode(model.QrText, QRCodeGenerator.ECCLevel.H);

            SvgQRCode qr = new SvgQRCode(data);

            SvgQRCode.SvgLogo logoObj = null;


            if (model.QrLogo != null && !string.IsNullOrEmpty(model.QrLogo.Logo))
            {

                // SVG строка
                if (model.QrLogo.Logo.TrimStart().StartsWith("<svg"))
                {
                    logoObj = new SvgQRCode.SvgLogo(model.QrLogo.Logo, model.QrLogo.LogoSizePercent);
                }
                else
                {
                    // Base64 PNG/JPG
                    try
                    {
                        byte[] bytes = Convert.FromBase64String(model.QrLogo.Logo);
                        using (var ms = new MemoryStream(bytes))
                        {
                            var bmp = new Bitmap(ms);
                            logoObj = new SvgQRCode.SvgLogo(bmp, model.QrLogo.LogoSizePercent);
                        }
                    }
                    catch
                    {
                        logoObj = null;
                    }
                }
            }

            string svg = qr.GetGraphic(
                        pixelsPerModule: model.PixelPerModule,
                        darkColorHex: model.QrCodeColor,
                        lightColorHex: model.BackgroundColor,
                        drawQuietZones: true,
                        sizingMode: SvgQRCode.SizingMode.ViewBoxAttribute,
                        logo: logoObj
                    );

            XDocument xDoc = XDocument.Parse(svg);
            XNamespace ns = xDoc.Root.Name.Namespace;
            XElement rootSvg = xDoc.Root;

            //AddQrGradientWithRoundedCorners(rootSvg, ns, model, data);

            if (logoObj != null)
            {
                XElement logoSvg = GetLogo(rootSvg, ns);

                if (model.QrLogo.IsQrColor && model.QrGradient == null)
                {
                    ChangeSvgIconColor(logoSvg, model.QrCodeColor);
                }
            }

            if (model.QrGradient != null && !string.IsNullOrEmpty(model.QrGradient.ColorEnd) && !string.IsNullOrEmpty(model.QrGradient.ColorStart))
            {
                AddQrGradient(rootSvg, ns, model);

                if (model.QrLogo != null && model.QrLogo.IsQrColor)
                {
                    if (model.QrGradient.IsLogoInverted)
                    {
                        XElement logoSvg = GetLogo(rootSvg, ns);
                        ChangeSvgIconColor(logoSvg, model.QrCodeColor);
                    }

                    MoveLogoToMask(rootSvg, ns);
                }
            }

            if (model.BottomText != null && !string.IsNullOrEmpty(model.BottomText.Text))
            {
                InsertQrButtomText(rootSvg, ns, model);
            }

            return Encoding.UTF8.GetBytes(xDoc.ToString());
        }

        public static string GenerateRoundedCell(int x, int y, int size, int radius, bool[,] grid, int col, int row)
        {
            bool IsWhiteCell(int c, int r)
            {
                if (c < 0 || r < 0 || c >= grid.GetLength(0) || r >= grid.GetLength(1))
                    return true; // граница считается белой
                return grid[c, r];
            }

            bool tl = IsWhiteCell(col - 1, row) && IsWhiteCell(col, row - 1);
            bool tr = IsWhiteCell(col + 1, row) && IsWhiteCell(col, row - 1);
            bool bl = IsWhiteCell(col - 1, row) && IsWhiteCell(col, row + 1);
            bool br = IsWhiteCell(col + 1, row) && IsWhiteCell(col, row + 1);

            string path =
                "M" + (x + (tl ? radius : 0)) + "," + y + " " +
                "H" + (x + size - (tr ? radius : 0)) + " " +
                (tr ? "A" + radius + "," + radius + " 0 0 1 " + (x + size) + "," + (y + radius) + " " : "") +
                "V" + (y + size - (br ? radius : 0)) + " " +
                (br ? "A" + radius + "," + radius + " 0 0 1 " + (x + size - radius) + "," + (y + size) + " " : "") +
                "H" + (x + (bl ? radius : 0)) + " " +
                (bl ? "A" + radius + "," + radius + " 0 0 1 " + x + "," + (y + size - radius) + " " : "") +
                "V" + (y + (tl ? radius : 0)) + " " +
                (tl ? "A" + radius + "," + radius + " 0 0 1 " + (x + radius) + "," + y + " " : "") +
                "Z";

            return "<path d=\"" + path + "\" />";
        }

        private static XElement GetLogo(XElement rootSvg, XNamespace ns)
        {
            XElement logoSvg = rootSvg.Element(ns + "svg");

            return logoSvg;
        }

        private static void MoveLogoToMask(XElement rootSvg, XNamespace ns)
        {
            XElement logo = GetLogo(rootSvg, ns);

            XElement mask = GetElementById(rootSvg, ns, "qrMask");

            mask.Add(logo);

            logo.Remove();
        }

        public static XElement GetElementById(XElement rootSvg, XNamespace ns, string id)
        {
            XElement element = rootSvg.Descendants()
                .FirstOrDefault(x => (string)x.Attribute("id") == id);

            return element;
        }

        public static void AddQrGradient(XElement rootSvg, XNamespace ns, SvgQrModel model)
        {
            XElement defs = new XElement(ns + "defs",
                new XAttribute("id", "defsId")
                );

            XElement linearGradient = new XElement(ns + "linearGradient",
                    new XAttribute("id", "qrGradient")
                );

            GetGradientDirectionAttribute(model.QrGradient.Direction, linearGradient);

            XElement stop1 = new XElement(ns + "stop",
                    new XAttribute("offset", "0%"),
                    new XAttribute("stop-color", model.QrGradient.ColorStart)
                    );
            XElement stop2 = new XElement(ns + "stop",
                    new XAttribute("offset", "100%"),
                    new XAttribute("stop-color", model.QrGradient.ColorEnd)
                    );

            linearGradient.Add(stop1, stop2);

            XElement mask = new XElement(ns + "mask", new XAttribute("id", "qrMask"));

            var rects = rootSvg.Elements(ns + "rect").ToList();

            foreach (var item in rects)
            {

                string x = item.Attribute("x").Value;
                string y = item.Attribute("y").Value;

                if (x == "0" && y == "0")
                {
                    continue;
                }

                if (model.QrGradient != null)
                    item.SetAttributeValue("fill", "white");
                else
                    item.SetAttributeValue("fill", model.QrCodeColor);

                item.Remove();
                mask.Add(item);
            }

            defs.Add(linearGradient, mask);


            rootSvg.AddFirst(defs);

            XElement rectBackground = new XElement(ns + "rect",
                new XAttribute("width", "100%"),
                new XAttribute("height", "100%"),
                new XAttribute("fill", "url(#qrGradient)"),
                new XAttribute("mask", "url(#qrMask)")
                );

            rootSvg.Add(rectBackground);
        }

        private static void InsertQrButtomText(XElement rootSvg, XNamespace ns, SvgQrModel model)
        {
            rootSvg.Attribute("viewBox").Value = "0 0 370 420";

            var rect = rootSvg.Descendants(ns + "rect").FirstOrDefault(x => x.Attribute("x")?.Value == "0" && x.Attribute("y")?.Value == "0");
            rect.SetAttributeValue("height", "420");

            QrText qrText = model.BottomText;

            XElement text = new XElement(ns + "text",
                    new XAttribute("x", "50%"),
                    new XAttribute("y", "380"),
                    new XAttribute("text-anchor", "middle"),
                    new XAttribute("font-family", qrText.FontFamily),
                    new XAttribute("font-size", qrText.FontSize),
                    new XAttribute("font-weight", qrText.FontWeight),
                    new XAttribute("fill", (model.QrGradient == null) ? model.QrCodeColor : "url(#qrGradient)"),
                    qrText.Text
                );

            rootSvg.Add(text);
        }

        private static void ChangeSvgIconColor(XElement logo, string qrColor = "white")
        {
            if (logo != null)
            {
                XNamespace ns = logo.Name.Namespace;

                XElement firstRect = logo.Element(ns + "rect");

                if (firstRect != null)
                {
                    RemovePropertyFromStyle(firstRect, "stop-color");
                    RemovePropertyFromStyle(firstRect, "fill");

                    firstRect.SetAttributeValue("fill", "none");
                }

                foreach (var item in logo.DescendantsAndSelf().Attributes(ns + "fill"))
                {
                    item.Value = qrColor;
                }

                foreach (var item in logo.Descendants(ns + "path"))
                {
                    RemovePropertyFromStyle(item, "fill");
                    item.SetAttributeValue("fill", qrColor);
                }

                foreach (var grad in logo.Descendants(ns + "linearGradient"))
                {

                    var stops = grad.Elements(ns + "stop").ToArray();

                    if (stops != null && stops.Any())
                    {
                        RemovePropertyFromStyle(stops[0], "stop-color");
                        stops[0].SetAttributeValue("stop-color", qrColor);

                        double colorBrightness = 0.3;

                        RemovePropertyFromStyle(stops[1], "stop-color");
                        string brighterColor = MakeBrighterColor(qrColor, colorBrightness);
                        stops[1].SetAttributeValue("stop-color", brighterColor);
                    }

                }
            }
        }

        private static void RemovePropertyFromStyle(XElement element, string propName)
        {
            XAttribute styleAttr = element.Attribute("style");
            if (styleAttr != null)
            {
                var styles = styleAttr.Value
                    .Split(';', (char)StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => !s.StartsWith(propName, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (styles.Length > 0)
                {
                    styleAttr.Value = string.Join(";", styles);
                }
                else
                {
                    styleAttr.Remove();
                }
            }
        }

        private static void RecolorSvgLogo(XElement logo, string baseColor)
        {
            if (logo == null) return;

            XNamespace ns = logo.GetDefaultNamespace();

            string brighterColor = MakeBrighterColor(baseColor, 0.5);

            // 1. Удаляем fill/stroke/style у всех элементов
            foreach (var elem in logo.DescendantsAndSelf())
            {
                elem.Attributes("fill").Remove();
                elem.Attributes("stroke").Remove();

                XAttribute style = elem.Attribute("style");
                if (style != null)
                    style.Remove();
            }

            // 2. Устанавливаем основной цвет fill всем рисующим элементам
            string[] drawable = { "path", "rect", "circle", "ellipse", "polygon", "polyline" };

            foreach (string name in drawable)
            {
                foreach (var el in logo.Descendants(ns + name))
                {
                    el.SetAttributeValue("fill", baseColor);
                }
            }

            // 3. Обрабатываем линейные и радиальные градиенты
            foreach (var grad in logo.Descendants().Where(x =>
                 x.Name.LocalName == "linearGradient" ||
                 x.Name.LocalName == "radialGradient"))
            {
                var stops = grad.Elements(ns + "stop").ToArray();
                if (stops.Length == 0) continue;

                // Первый stop — базовый цвет
                stops[0].SetAttributeValue("stop-color", baseColor);

                // Второй — ярче, если есть
                if (stops.Length > 1)
                    stops[1].SetAttributeValue("stop-color", brighterColor);
            }
        }

        private static void RemoveStyleInElement(XElement element)
        {
            XAttribute style = element.Attribute("style");

            if (style != null)
            {
                style.Remove();
            }
        }

        private static string MakeBrighterColor(string color, double amount = 0.2)
        {
            System.Drawing.Color c;

            try
            {
                c = ColorTranslator.FromHtml(color);
            }
            catch
            {
                return color;
            }

            int r = (int)(c.R + (255 - c.R) * amount);
            int g = (int)(c.G + (255 - c.G) * amount);
            int b = (int)(c.B + (255 - c.B) * amount);

            return $"#{r:X2}{g:X2}{b:X2}";
        }


        public static string SvgToBase64(string svgString)
        {
            // Преобразуем SVG в байты UTF-8
            byte[] svgBytes = Encoding.UTF8.GetBytes(svgString);

            // Конвертируем в Base64
            string base64 = Convert.ToBase64String(svgBytes);

            // Возвращаем строку для data URI
            return $"data:image/svg+xml;base64,{base64}";
        }

        //private static string BitmapToBase64(Bitmap bmp)
        //{
        //    using (var ms = new System.IO.MemoryStream())
        //    {
        //        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        //        return $"data:image/png;base64,{Convert.ToBase64String(ms.ToArray())}";

        //    }

        //}

        private static void GetGradientDirectionAttribute(string GradientDirection, XElement linearGradient)
        {
            string x1, y1, x2, y2;

            if (GradientDirection == null)
            {
                GradientDirection = string.Empty;
            }

            switch (GradientDirection)
            {
                case "horizontal":
                    x1 = "0%";
                    y1 = "0%";
                    x2 = "100%";
                    y2 = "0%";
                    break;
                case "vertical":
                    x1 = "0%";
                    y1 = "0%";
                    x2 = "0%";
                    y2 = "100%";
                    break;
                case "leftDiagonal":
                    x1 = "0%";
                    y1 = "0%";
                    x2 = "100%";
                    y2 = "100%";
                    break;
                case "rightDiagonal":
                    x1 = "100%";
                    y1 = "0%";
                    x2 = "0%";
                    y2 = "100%";
                    break;
                default:
                    x1 = "50%";
                    y1 = "50%";
                    x2 = "50%";
                    y2 = "50%";
                    break;
            }

            linearGradient.SetAttributeValue("x1", x1);
            linearGradient.SetAttributeValue("y1", y1);
            linearGradient.SetAttributeValue("x2", x2);
            linearGradient.SetAttributeValue("y2", y2);
        }

    }
}
