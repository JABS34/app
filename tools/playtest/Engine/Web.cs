using System;
using System.Net.Http;
using System.Text;

namespace UnityEngine
{
    public static class GUIUtility
    {
        public static string systemCopyBuffer { get; set; } = string.Empty;
    }
}
namespace UnityEngine.Networking
{
    public class UploadHandler { public string contentType { get; set; } internal byte[] Data; }
    public class UploadHandlerRaw : UploadHandler { public UploadHandlerRaw(byte[] data) => Data = data; }
    public class DownloadHandler { public string text { get; internal set; } = string.Empty; }
    public class DownloadHandlerBuffer : DownloadHandler { }

    /// <summary>
    /// The network of the phone. The calls go out for real, but only to the server that the session has started on this same
    /// machine. An answer takes what it would take over the air, in the time of the session.
    /// </summary>
    public sealed class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress, Success, ConnectionError, ProtocolError, DataProcessingError }
        public const string kHttpVerbPOST = "POST";

        private static readonly HttpClient Wire = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        /// <summary>The address that the game believes in, and where the server really is.</summary>
        public static string Known, Real;
        /// <summary>The phone has gone into a tunnel.</summary>
        public static bool IsCut;
        /// <summary>Seconds that an answer takes.</summary>
        public static float Delay = 0.12f;
        public static int Calls { get; private set; }

        private readonly string url;
        public UploadHandler uploadHandler { get; set; }
        public DownloadHandler downloadHandler { get; set; }
        public int timeout { get; set; }
        public int redirectLimit { get; set; } = 32;
        public Result result { get; private set; }
        public long responseCode { get; private set; }

        public UnityWebRequest(string url, string method)
        {
            this.url = url;
            if (method != kHttpVerbPOST) throw new NotSupportedException(method);
        }

        public void SetRequestHeader(string name, string value) => LastHeader = name + ": " + value;
        /// <summary>The last thing that was said beside a call.</summary>
        public static string LastHeader { get; private set; }

        public UnityWebRequestAsyncOperation SendWebRequest()
        {
            Calls++;
            UnityWebRequestAsyncOperation going = new UnityWebRequestAsyncOperation { until = Time.unscaledTime + (IsCut ? timeout : Delay) };
            if (IsCut || Real == null || url != Known)
            {
                result = Result.ConnectionError;
                return going;
            }
            (int status, string body) = Post(Encoding.UTF8.GetString(uploadHandler.Data));
            responseCode = status;
            downloadHandler.text = body;
            result = status < 400 ? Result.Success : Result.ProtocolError;
            return going;
        }

        /// <summary>One call to the real server, also for whoever plays the other phone. The server lives in the time of the session.</summary>
        public static (int, string) Post(string json)
        {
            using HttpRequestMessage message = new HttpRequestMessage(HttpMethod.Post, Real) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            message.Headers.Add("X-Session-Time", ((long)(Time.unscaledTimeAsDouble * 1000)).ToString());
            using HttpResponseMessage answer = Wire.Send(message);
            return ((int)answer.StatusCode, answer.Content.ReadAsStringAsync().Result);
        }

        public void Dispose() { }
    }

    public class UnityWebRequestAsyncOperation : AsyncOperation
    {
        internal float until;
        internal override bool done { get => Time.unscaledTime >= until; set { } }
    }
}
