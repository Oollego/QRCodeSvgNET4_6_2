using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Http;
using QRCodeSvgNET4_6_2.Helpers;
using QRCodeSvgNET4_6_2.Models;
using QRCodeSvgNET4_6_2.Services;

namespace QRCodeSvgNET4_6_2.Controllers
{
    public class QrCodeGeneratorController : ApiController
    {
        [HttpPost]
        [Route("api/download/svg")]
        public HttpResponseMessage DownloadCustomQRCodeSvg([FromBody] SvgQrModel model)
        {
            byte[] svgBytes = QrCodeService.RenderCustomQr(model);

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(svgBytes)
            };

            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/svg+xml");
            response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline")
            {
                FileName = "1111-qr.svg"
            };

            return response;
        }

        [HttpPost]
        [Route("api/download/svg2")]
        public HttpResponseMessage DownloadCustomQRCodeSvg()
        {
            byte[] svgBytes = QrRounded.Generate("https://unil.ink/");

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(svgBytes)
            };

            response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/svg+xml");
            response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline")
            {
                FileName = "1111-qr.svg"
            };

            return response;
        }
    }
}
