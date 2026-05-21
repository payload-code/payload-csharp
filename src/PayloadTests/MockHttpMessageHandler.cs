using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Payload.Tests
{
    internal class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage response;

        public MockHttpMessageHandler(
            string responseBody,
            string mediaType = "application/json",
            HttpStatusCode statusCode = HttpStatusCode.OK,
            Encoding encoding = null)
        {
            response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(
                    responseBody,
                    encoding ?? Encoding.UTF8,
                    mediaType)
            };
        }

        public HttpRequestMessage CapturedRequest { get; private set; }
        public byte[] RequestBodyBytes { get; private set; }
        public MediaTypeHeaderValue ContentType { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CapturedRequest = request;
            if (request.Content != null)
            {
                RequestBodyBytes = await request.Content.ReadAsByteArrayAsync();
                ContentType = request.Content.Headers.ContentType;
            }

            return response;
        }
    }
}