using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace CodexOverture.Tests
{
    internal static class CdpClientTests
    {
        private sealed class FakeTransport : ICdpTransport
        {
            private readonly BlockingCollection<string> sent = new BlockingCollection<string>();
            private readonly BlockingCollection<string> incoming = new BlockingCollection<string>();

            public Task SendAsync(string text)
            {
                sent.Add(text);
                return Task.FromResult(0);
            }

            public Task<string> ReceiveAsync()
            {
                return Task.Run(() =>
                {
                    string text;
                    return incoming.TryTake(out text, Timeout.Infinite) ? text : null;
                });
            }

            public void Dispose()
            {
            }

            internal void Push(string text) { incoming.Add(text); }

            internal void CloseRemote() { incoming.CompleteAdding(); }

            internal int NextSentId()
            {
                string text;
                if (!sent.TryTake(out text, 2000)) throw new Exception("nothing was sent");
                return Convert.ToInt32(Json.ReadObject(text)["id"]);
            }
        }

        private static T Wait<T>(Task<T> task)
        {
            if (!task.Wait(5000)) throw new Exception("task did not finish");
            return task.Result;
        }

        [Test]
        private static void ResponseCompletesMatchingCommand()
        {
            var transport = new FakeTransport();
            var client = new CdpClient(transport);
            client.Start();
            Task<IDictionary<string, object>> call = client.SendAsync("Page.enable");
            int id = transport.NextSentId();
            transport.Push("{\"id\":" + id + ",\"result\":{\"answer\":42}}");
            Assert.Equal(42, Convert.ToInt32(Wait(call)["answer"]), "result");
        }

        [Test]
        private static void ErrorResponseThrowsCdpException()
        {
            var transport = new FakeTransport();
            var client = new CdpClient(transport);
            client.Start();
            Task<IDictionary<string, object>> call = client.SendAsync("Page.enable");
            transport.Push("{\"id\":" + transport.NextSentId() + ",\"error\":{\"message\":\"nope\"}}");
            AggregateException error = Assert.Throws<AggregateException>(() => call.Wait(5000));
            Assert.True(error.InnerException is CdpException && error.InnerException.Message == "nope", "CdpException with message");
        }

        [Test]
        private static void EventsReachSubscribers()
        {
            var transport = new FakeTransport();
            var client = new CdpClient(transport);
            var received = new TaskCompletionSource<string>();
            client.EventReceived += (method, parameters) => received.TrySetResult(method + ":" + Json.Str(parameters, "name"));
            client.Start();
            transport.Push("{\"method\":\"Runtime.bindingCalled\",\"params\":{\"name\":\"__overtureHost\",\"payload\":\"{}\"}}");
            Assert.Equal("Runtime.bindingCalled:__overtureHost", Wait(received.Task), "event");
        }

        [Test]
        private static void EvaluateReturnsValuesAndSurfacesPageExceptions()
        {
            var transport = new FakeTransport();
            var client = new CdpClient(transport);
            client.Start();
            Task<object> ok = client.EvaluateAsync("1+1");
            transport.Push("{\"id\":" + transport.NextSentId() + ",\"result\":{\"result\":{\"type\":\"number\",\"value\":2}}}");
            Assert.Equal(2, Convert.ToInt32(Wait(ok)), "value");

            Task<object> bad = client.EvaluateAsync("boom()");
            transport.Push("{\"id\":" + transport.NextSentId() + ",\"result\":{\"result\":{},\"exceptionDetails\":" +
                "{\"text\":\"Uncaught\",\"exception\":{\"description\":\"ReferenceError: boom is not defined\"}}}}");
            AggregateException error = Assert.Throws<AggregateException>(() => bad.Wait(5000));
            Assert.True(error.InnerException.Message.Contains("boom is not defined"), "exception description");
        }

        [Test]
        private static void ClosingFailsPendingCommands()
        {
            var transport = new FakeTransport();
            var client = new CdpClient(transport);
            var closed = new TaskCompletionSource<bool>();
            client.Closed += () => closed.TrySetResult(true);
            client.Start();
            Task<IDictionary<string, object>> call = client.SendAsync("Page.enable");
            transport.NextSentId();
            transport.CloseRemote();
            Assert.True(Wait(closed.Task), "closed event");
            Assert.Throws<AggregateException>(() => call.Wait(5000));
        }
    }
}
