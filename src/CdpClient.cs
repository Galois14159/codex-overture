using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CodexOverture
{
    internal interface ICdpTransport : IDisposable
    {
        Task SendAsync(string text);

        // Returns null once the connection is closed.
        Task<string> ReceiveAsync();
    }

    internal sealed class CdpException : Exception
    {
        internal CdpException(string message) : base(message)
        {
        }
    }

    internal sealed class WebSocketTransport : ICdpTransport
    {
        private readonly ClientWebSocket socket = new ClientWebSocket();
        private readonly byte[] buffer = new byte[64 * 1024];

        internal static async Task<WebSocketTransport> ConnectAsync(Uri url, TimeSpan timeout)
        {
            var transport = new WebSocketTransport();
            transport.socket.Options.Proxy = null;
            using (var cancel = new CancellationTokenSource(timeout))
            {
                try
                {
                    await transport.socket.ConnectAsync(url, cancel.Token).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    transport.Dispose();
                    throw;
                }
            }
            return transport;
        }

        public Task SendAsync(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            return socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        public async Task<string> ReceiveAsync()
        {
            using (var message = new MemoryStream())
            {
                while (true)
                {
                    WebSocketReceiveResult result = await socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer), CancellationToken.None).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close) return null;
                    message.Write(buffer, 0, result.Count);
                    if (result.EndOfMessage)
                        return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                }
            }
        }

        public void Dispose()
        {
            socket.Dispose();
        }
    }

    // Chrome DevTools Protocol over one page connection. Events are raised on a
    // thread-pool thread; callers marshal to their own dispatcher.
    internal sealed class CdpClient : IDisposable
    {
        private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);
        private readonly ICdpTransport transport;
        private readonly ConcurrentDictionary<int, TaskCompletionSource<IDictionary<string, object>>> pending =
            new ConcurrentDictionary<int, TaskCompletionSource<IDictionary<string, object>>>();
        private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
        private int nextId;

        internal CdpClient(ICdpTransport transport)
        {
            if (transport == null) throw new ArgumentNullException("transport");
            this.transport = transport;
        }

        internal event Action<string, IDictionary<string, object>> EventReceived;

        internal event Action Closed;

        internal static async Task<CdpClient> ConnectAsync(Uri url, TimeSpan timeout)
        {
            return new CdpClient(await WebSocketTransport.ConnectAsync(url, timeout).ConfigureAwait(false));
        }

        internal void Start()
        {
            Task.Run(() => ReceiveLoopAsync());
        }

        internal async Task<IDictionary<string, object>> SendAsync(string method,
            IDictionary<string, object> parameters = null, TimeSpan? timeout = null)
        {
            int id = Interlocked.Increment(ref nextId);
            var completion = new TaskCompletionSource<IDictionary<string, object>>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            pending[id] = completion;
            var message = new Dictionary<string, object>
            {
                { "id", id },
                { "method", method },
                { "params", parameters ?? new Dictionary<string, object>() }
            };

            await sendLock.WaitAsync().ConfigureAwait(false);
            try
            {
                await transport.SendAsync(Json.Write(message)).ConfigureAwait(false);
            }
            catch (Exception)
            {
                TaskCompletionSource<IDictionary<string, object>> removed;
                pending.TryRemove(id, out removed);
                throw;
            }
            finally
            {
                sendLock.Release();
            }

            Task finished = await Task.WhenAny(completion.Task, Task.Delay(timeout ?? DefaultTimeout)).ConfigureAwait(false);
            if (finished != completion.Task)
            {
                TaskCompletionSource<IDictionary<string, object>> removed;
                pending.TryRemove(id, out removed);
                throw new TimeoutException("CDP " + method + " timed out.");
            }
            return await completion.Task.ConfigureAwait(false);
        }

        // userGesture lets page scripts start audible playback.
        internal async Task<object> EvaluateAsync(string expression, TimeSpan? timeout = null)
        {
            var parameters = new Dictionary<string, object>
            {
                { "expression", expression },
                { "returnByValue", true },
                { "awaitPromise", true },
                { "userGesture", true }
            };
            IDictionary<string, object> result = await SendAsync("Runtime.evaluate", parameters, timeout).ConfigureAwait(false);
            IDictionary<string, object> exception = Json.Obj(result, "exceptionDetails");
            if (exception != null)
            {
                string description = Json.Str(Json.Obj(exception, "exception"), "description");
                throw new CdpException(description ?? Json.Str(exception, "text") ?? "Page script failed.");
            }
            IDictionary<string, object> value = Json.Obj(result, "result");
            object data;
            return value != null && value.TryGetValue("value", out data) ? data : null;
        }

        public void Dispose()
        {
            transport.Dispose();
        }

        private async Task ReceiveLoopAsync()
        {
            try
            {
                while (true)
                {
                    string text = await transport.ReceiveAsync().ConfigureAwait(false);
                    if (text == null) break;
                    Dispatch(text);
                }
            }
            catch (Exception)
            {
                // A disposed or broken socket ends the session like a normal close.
            }
            finally
            {
                foreach (KeyValuePair<int, TaskCompletionSource<IDictionary<string, object>>> entry in pending)
                    entry.Value.TrySetException(new CdpException("The CDP connection closed."));
                pending.Clear();
                Action closed = Closed;
                if (closed != null) closed();
            }
        }

        private void Dispatch(string text)
        {
            IDictionary<string, object> message;
            try { message = Json.ReadObject(text); }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }

            object idValue;
            if (message.TryGetValue("id", out idValue))
            {
                TaskCompletionSource<IDictionary<string, object>> completion;
                if (!pending.TryRemove(Convert.ToInt32(idValue), out completion)) return;
                IDictionary<string, object> error = Json.Obj(message, "error");
                if (error != null)
                    completion.TrySetException(new CdpException(Json.Str(error, "message") ?? "CDP error."));
                else
                    completion.TrySetResult(Json.Obj(message, "result") ?? new Dictionary<string, object>());
                return;
            }

            string method = Json.Str(message, "method");
            Action<string, IDictionary<string, object>> handler = EventReceived;
            if (method != null && handler != null)
                handler(method, Json.Obj(message, "params") ?? new Dictionary<string, object>());
        }
    }
}
