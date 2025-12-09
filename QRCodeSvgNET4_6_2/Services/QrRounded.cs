using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Linq;
using System.Web;
using QRCoder;
using System.Globalization;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Media.Media3D;
using System.Windows;
using System.Xml.Linq;
using System.Collections;
using System.IO;
using System.Web.Hosting;
using System.Web.UI;
using QRCodeSvgNET4_6_2.Models;
using System.Reflection;
using System.Windows.Media;
using SkiaSharp;
using System.Web.Http.Results;
using System.Windows.Controls;

namespace QRCodeSvgNET4_6_2.Services
{
    public class QrRounded
    {
        public static byte[] Generate(string text)
        {
            QRCodeGenerator gen = new QRCodeGenerator();
            QRCodeData data = gen.CreateQrCode(text, QRCodeGenerator.ECCLevel.H);


            double logoPercent = 20;
            int logoMargin = 20;
            bool isCircle = true;
            string qrColor = "121172";
            string backgroundColor = "";
            string direction = "leftDiagonal";
            

            IEnumerable<GradientData> gradientData = new List<GradientData>{
                new GradientData() { Position = 0, Color = "#833ab4" },
                new GradientData() { Position = 50, Color = "#fd221d" },
                new GradientData() { Position = 100, Color = "#fcb045" }
            };

            //радиус скругления
            int moduleSize = 20;
            double radius = 10;

            int matrixSize = data.ModuleMatrix.Count;
            int logoAriaModules = (int)Math.Round(matrixSize * logoPercent / 100.0);

            ModifyMatrixForLogo(data, logoAriaModules, isCircle);

            bool[,] matrix = ConvertToBoolMatrix(data.ModuleMatrix);

            var svgPath = new StringBuilder();

            for (int y = 0; y < matrixSize; y++)
            {
                for (int x = 0; x < matrixSize; x++)
                {
                    if (matrix[y, x])
                    {
                        bool topLeft = true;
                        bool topRight = true;
                        bool bottomRight = true;
                        bool bottomLeft = true;

                        // Сосед справа
                        if (IsDark(matrix, x + 1, y))
                        {
                            topRight = false;
                            bottomRight = false;
                        }
                        // Сосед снизу
                        if (IsDark(matrix, x, y + 1))
                        {
                            bottomLeft = false;
                            bottomRight = false;
                        }
                        // Сосед слева
                        if (IsDark(matrix, x - 1, y))
                        {
                            topLeft = false;
                            bottomLeft = false;
                        }
                        // Сосед сверху
                        if (IsDark(matrix, x, y - 1))
                        {
                            topLeft = false;
                            topRight = false;
                        }

                        svgPath.Append(CreateRoundedModuleForPath(
                                x * moduleSize,
                                y * moduleSize,
                                moduleSize,
                                moduleSize,
                                radius,
                                topLeft, topRight, bottomRight, bottomLeft
                            ));
                    }
                }
            }
           
            float windowPixels = logoAriaModules * moduleSize;
            float innerWindow = windowPixels - logoMargin * 2;

            int holstSize = moduleSize * matrixSize;
            int logoWidth = (int)innerWindow; // ширина логотипа
            int logoHeight = logoWidth; // высота логотипа (если логотип квадратный)

            string svg = CreateSvgQr(holstSize, svgPath.ToString(), logoWidth, logoHeight, gradientData, direction, backgroundColor, qrColor);

            return Encoding.UTF8.GetBytes(svg);
        }

        public static string CreateSvgQr(
            int holstSize, 
            string svgPath = null,
            int logoWidth = 10,
            int logoHeight = 10,
            IEnumerable<GradientData> gradient = null,
            string gradientDirection = "leftDiagonal",
            string backgroundColor = "#fff",
            string qrColor = "#000"
            )
        {
            XNamespace svgNs = "http://www.w3.org/2000/svg";
            XNamespace xlinkNs = "http://www.w3.org/1999/xlink";

            var doc = new XDocument(
                    new XElement(svgNs + "svg",
                        new XAttribute("width", holstSize),
                        new XAttribute("height", holstSize),
                        new XAttribute("viewBox", $"0 0 {holstSize} {holstSize}"),
                        new XAttribute(XNamespace.Xmlns + "xlink", xlinkNs)
                    )
                );

            XElement path = new XElement(svgNs + "path",
                            new XAttribute("fill", $"{TryParseColor(qrColor)}"),
                            new XAttribute("d", svgPath.ToString()));

            AddQrBackground(doc.Root, svgNs, backgroundColor);

            if (gradient != null && gradient.Any())
            {
                AddQrGradient(doc.Root, path, svgNs, gradient, gradientDirection);
            }
            else
            {
                doc.Root.Add(path);
            }

            string logoPath = HostingEnvironment.MapPath("~/logo.png");

            if (File.Exists(logoPath))
            {
                byte[] imageBytes = File.ReadAllBytes(logoPath);
                string base64 = Convert.ToBase64String(imageBytes);
                string dataUri = $"data:image/png;base64,{base64}";

                doc.Root.Add(
                   new XElement(svgNs + "image",
                   new XAttribute("href", $"{dataUri}"),
                   new XAttribute("x", (holstSize - logoWidth) / 2),
                   new XAttribute("y", (holstSize - logoHeight) / 2),
                   new XAttribute("width", logoWidth),
                   new XAttribute("height", logoHeight)
                   )
               );
            }

            return doc.ToString();
        }

        public static void AddQrBackground(XElement rootSvg, XNamespace ns, string color)
        {
            color = TryParseColor(color);

            XElement rect = new XElement(ns + "rect",
                new XAttribute("width", "100%"),
                new XAttribute("height", "100%"),
                new XAttribute("fill", $"{color}")
                );

            rootSvg.Add(rect);
        }

        public static void AddQrGradient(XElement rootSvg, XElement path, XNamespace ns, IEnumerable<GradientData> colors, string direction)
        {
            if (colors == null && !colors.Any() && rootSvg == null && path == null )
            {
                return;
            }

            XElement defs = new XElement(ns + "defs",
                new XAttribute("id", "defsId")
                );

            XElement linearGradient = new XElement(ns + "linearGradient",
                    new XAttribute("id", "qrGradient")
                );

            GetSvgGradientDirectionAttribute(direction, linearGradient);

            string blackDefaultColor = "000";

            foreach (var item in colors)
            {

                string color = TryParseColor(item.Color, blackDefaultColor);

                XElement stop = new XElement(ns + "stop",
                   new XAttribute("offset", $"{item.Position}%"),
                   new XAttribute("stop-color", color));

                linearGradient.Add(stop);
            }

            XElement mask = new XElement(ns + "mask", new XAttribute("id", "qrMask"));

            path.SetAttributeValue("fill", "#fff");

            mask.Add(path);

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

        private static string TryParseColor(string color, string defaultColor = "#fff")
        {
            try
            {
                var sk = SKColor.Parse(color);

                // Преобразуем обратно в #RRGGBB
                return $"#{sk.Red:X2}{sk.Green:X2}{sk.Blue:X2}";
            }
            catch
            {
                return defaultColor;
            }
        }

        //private static bool TryParseColor(string input, out string fixedColor)
        //{
        //    try
        //    {
        //        var sk = SKColor.Parse(input);
        //        fixedColor = $"#{sk.Red:X2}{sk.Green:X2}{sk.Blue:X2}";
        //        return true;
        //    }
        //    catch
        //    {
        //        fixedColor = FallbackColor;
        //        return false;
        //    }
        //}

        private static void GetSvgGradientDirectionAttribute(string GradientDirection, XElement linearGradient)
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

        //Рисуем 
        private static string CreateRoundedModuleForPath(double x, double y, double w, double h, double r,
                               bool topLeft, bool topRight, bool bottomRight, bool bottomLeft)
        {
            var sb = new StringBuilder();

            sb.Append($"M{x + (topLeft ? r : 0)} {y} ");
            sb.Append($"H{x + w - (topRight ? r : 0)} ");

            if (topRight)
            {
                sb.Append($"A{r} {r} 0 0 1 {x + w} {y + r} ");
            }
            else
            {
                sb.Append($"V{y} ");
            }

            sb.Append($"V{y + h - (bottomRight ? r : 0)} ");

            if (bottomRight)
            {
                sb.Append($"A{r} {r} 0 0 1 {x + w - r} {y + h} ");
            }
            else
            {
                sb.Append($"H{x + w} ");
            }

            sb.Append($"H{x + (bottomLeft ? r : 0)} ");

            if (bottomLeft)
            {
                sb.Append($"A{r} {r} 0 0 1 {x} {y + h - r} ");
            }
            else
            {
                sb.Append($"V{y + h} ");
            }

            sb.Append($"V{y + (topLeft ? r : 0)} ");

            if (topLeft)
            {
                sb.Append($"A{r} {r} 0 0 1 {x + r} {y} ");
            }

            sb.Append(" Z");

            return sb.ToString();
        }

        // false если вышли за границы
        private static bool IsDark(bool[,] matrix, int x, int y)
        {
            if (x < 0 || y < 0 || x >= matrix.GetLength(1) || y >= matrix.GetLength(0))
                return false;
            return matrix[y, x];
        }

        public static void ModifyMatrixForLogo(QRCodeData data, int logoAriaModules, bool isCircle)
        {
            var matrix = data.ModuleMatrix;
            int matrixSize = matrix.Count;
            int half;

            if (isCircle)
            {
                half = logoAriaModules / 2 + 1;
            }
            else
            {
                half = logoAriaModules / 2;
            }


            int cx = matrixSize / 2;
            int cy = matrixSize / 2;

            for (int y = 0; y < matrixSize; y++)
            {
                for (int x = 0; x < matrixSize; x++)
                {
                    bool inside;

                    if (isCircle)
                    {
                        int dx = x - cx;
                        int dy = y - cy;
                        inside = dx * dx + dy * dy <= half * half;
                    }
                    else
                    {
                        inside =
                            x >= cx - half &&
                            x <= cx + half &&
                            y >= cy - half &&
                            y <= cy + half;
                    }

                    if (inside)
                        matrix[y][x] = false;
                }
            }
        }

        private static bool[,] ConvertToBoolMatrix(object rawData)
        {
            // Вариант 1: Если это List<BitArray> (стандарт QRCoder)
            if (rawData is List<BitArray> listParams)
            {
                int size = listParams.Count;
                bool[,] result = new bool[size, size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        result[y, x] = listParams[y][x];
                    }
                }
                return result;
            }

            // Вариант 2: Если это уже bool[,] (в некоторых версиях)
            if (rawData is bool[,] matrix)
            {
                return matrix;
            }

            throw new Exception("Неизвестный формат данных от QRCoder: " + rawData.GetType().Name);
        }
    }
}
