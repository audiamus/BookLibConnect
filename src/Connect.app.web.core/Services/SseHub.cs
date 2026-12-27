using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;

namespace core.audiamus.connect.app.web.Services {
  public record SseMessage (string Event, string Data);

  public sealed class SseHub {
    private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions {
      PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly ConcurrentDictionary<Guid, Channel<SseMessage>> _clients = new ();

    public async IAsyncEnumerable<SseMessage> SubscribeAsync ([EnumeratorCancellation] CancellationToken cancellationToken) {
      var id = Guid.NewGuid ();
      var channel = Channel.CreateBounded<SseMessage> (new BoundedChannelOptions (256) {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleReader = true,
        SingleWriter = false,
      });
      _clients[id] = channel;

      try {
        await foreach (var msg in channel.Reader.ReadAllAsync (cancellationToken)) {
          yield return msg;
        }
      } finally {
        _clients.TryRemove (id, out _);
        channel.Writer.TryComplete ();
      }
    }

    public void Publish (string eventName, object payload) {
      if (_clients.IsEmpty)
        return;

      string json = JsonSerializer.Serialize (payload, _jsonOptions);
      var msg = new SseMessage (eventName, json);

      foreach (var kvp in _clients) {
        kvp.Value.Writer.TryWrite (msg);
      }
    }
  }
}
