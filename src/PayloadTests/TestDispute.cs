using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.IO;
using System.Text;

namespace Payload.Tests
{
    public class TestDispute
    {
        const string DisputeJson = @"{
            ""id"": ""dsp_1"",
            ""object"": ""dispute"",
            ""amount"": 10.0,
            ""status"": ""open"",
            ""number"": ""DIS-000001"",
            ""due_date"": ""2026-12-31"",
            ""transaction_id"": ""txn_1"",
            ""reason"": { ""code"": ""10.4"", ""type"": ""fraudulent"", ""description"": ""Fraud"" },
            ""stages"": [ { ""id"": ""dst_1"", ""object"": ""dispute_stage"", ""dispute_id"": ""dsp_1"", ""type"": ""open"" } ],
            ""responses"": []
        }";

        static Payload.Session MockSession(MockHttpMessageHandler handler)
        {
            var session = new Payload.Session("test_key");
            session._httpMessageHandler = handler;
            return session;
        }

        [Test]
        public void test_get_dispute()
        {
            var handler = new MockHttpMessageHandler(DisputeJson);
            var session = MockSession(handler);

            dynamic dispute = session.Dispute.Get("dsp_1");

            ClassicAssert.AreEqual("GET", handler.CapturedRequest.Method.Method);
            ClassicAssert.IsTrue(handler.CapturedRequest.RequestUri.AbsolutePath.EndsWith("/disputes/dsp_1"));
            ClassicAssert.AreEqual(typeof(pl.Dispute), dispute.GetType());
            ClassicAssert.AreEqual("open", dispute.status);
            ClassicAssert.AreEqual("fraudulent", dispute.reason.type);
            ClassicAssert.AreEqual(typeof(pl.DisputeStage), dispute.stages[0].GetType());
        }

        [Test]
        public void test_filter_disputes()
        {
            var handler = new MockHttpMessageHandler(
                "{\"object\":\"list\",\"values\":[" + DisputeJson + "]}");
            var session = MockSession(handler);

            var disputes = session.Dispute.FilterBy(new { status = "open" }).All();

            var req = handler.CapturedRequest;
            ClassicAssert.IsTrue(req.RequestUri.AbsolutePath.EndsWith("/disputes"));
            StringAssert.Contains("status=open", req.RequestUri.Query);
            ClassicAssert.AreEqual(1, disputes.Count);
            ClassicAssert.AreEqual(typeof(pl.Dispute), disputes[0].GetType());
        }

        [Test]
        public void test_forfeit_dispute()
        {
            var session = MockSession(new MockHttpMessageHandler(DisputeJson));
            dynamic dispute = session.Dispute.Get("dsp_1");

            var updateHandler = new MockHttpMessageHandler(
                "{\"id\":\"dsp_1\",\"object\":\"dispute\",\"status\":\"forfeited\"}");
            session._httpMessageHandler = updateHandler;

            dispute.Update(new { status = "forfeited" });

            var req = updateHandler.CapturedRequest;
            ClassicAssert.AreEqual("PUT", req.Method.Method);
            ClassicAssert.IsTrue(req.RequestUri.AbsolutePath.EndsWith("/disputes/dsp_1"));
            StringAssert.Contains("\"status\":\"forfeited\"", Encoding.UTF8.GetString(updateHandler.RequestBodyBytes));
        }

        [Test]
        public void test_create_dispute_response_with_data_uri()
        {
            var handler = new MockHttpMessageHandler(
                "{\"id\":\"dre_1\",\"object\":\"dispute_response\",\"dispute_id\":\"dsp_1\",\"attachments\":[]}");
            var session = MockSession(handler);

            dynamic response = session.DisputeResponse.Create(new
            {
                dispute_id = "dsp_1",
                attachments = new[] {
                    new { file = new { data_uri = "data:application/pdf;base64,JVBERi0xLjQ=", filename = "receipt.pdf" } }
                }
            });

            ClassicAssert.AreEqual(typeof(pl.DisputeResponse), response.GetType());
            ClassicAssert.AreEqual("application/json", handler.ContentType.MediaType);
            var body = Newtonsoft.Json.Linq.JObject.Parse(Encoding.UTF8.GetString(handler.RequestBodyBytes));
            ClassicAssert.AreEqual("dsp_1", (string)body["dispute_id"]);
            ClassicAssert.AreEqual(
                "data:application/pdf;base64,JVBERi0xLjQ=", (string)body["attachments"][0]["file"]["data_uri"]);
            ClassicAssert.AreEqual("receipt.pdf", (string)body["attachments"][0]["file"]["filename"]);
        }

        [Test]
        public void test_create_dispute_response_with_file_stream()
        {
            var handler = new MockHttpMessageHandler(
                "{\"id\":\"dre_1\",\"object\":\"dispute_response\",\"dispute_id\":\"dsp_1\",\"attachments\":[]}");
            var session = MockSession(handler);

            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".pdf");
            File.WriteAllText(path, "%PDF-1.4 evidence");

            try
            {
                using (FileStream fs = File.Open(path, FileMode.Open))
                {
                    dynamic response = session.DisputeResponse.Create(new
                    {
                        dispute_id = "dsp_1",
                        attachments = new[] { new { file = fs } }
                    });

                    ClassicAssert.AreEqual(typeof(pl.DisputeResponse), response.GetType());
                }
            }
            finally
            {
                File.Delete(path);
            }

            var req = handler.CapturedRequest;
            ClassicAssert.AreEqual("POST", req.Method.Method);
            ClassicAssert.IsTrue(req.RequestUri.AbsolutePath.EndsWith("/dispute_responses"));
            ClassicAssert.AreEqual("multipart/form-data", handler.ContentType.MediaType);

            var body = Encoding.UTF8.GetString(handler.RequestBodyBytes);
            StringAssert.Contains("name=dispute_id", body);
            StringAssert.Contains("name=\"attachments[0][file]\"", body);
            StringAssert.Contains("%PDF-1.4 evidence", body);
        }

        [Test]
        public void test_dispute_child_object_endpoints()
        {
            var handler = new MockHttpMessageHandler("{\"object\":\"list\",\"values\":[]}");
            var session = MockSession(handler);

            session.DisputeStage.FilterBy(new { dispute_id = "dsp_1" }).All();
            ClassicAssert.IsTrue(handler.CapturedRequest.RequestUri.AbsolutePath.EndsWith("/dispute_stages"));

            session.DisputeResponse.FilterBy(new { dispute_id = "dsp_1" }).All();
            ClassicAssert.IsTrue(handler.CapturedRequest.RequestUri.AbsolutePath.EndsWith("/dispute_responses"));

            session.DisputeAttachment.FilterBy(new { response_id = "dre_1" }).All();
            ClassicAssert.IsTrue(handler.CapturedRequest.RequestUri.AbsolutePath.EndsWith("/dispute_attachments"));
        }
    }
}
