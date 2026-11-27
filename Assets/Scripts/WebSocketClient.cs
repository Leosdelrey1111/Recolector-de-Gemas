using System;
using System.Collections.Concurrent;
using UnityEngine;

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endif

/// <summary>
/// Cliente WebSocket multiplataforma (Editor/PC/Movil con ClientWebSocket y WebGL con jslib).
/// </summary>
public class WebSocketClient : MonoBehaviour
{
    public event Action OnConnected;
    public event Action<string> OnMessage;
    public event Action<string> OnError;
    public event Action OnDisconnected;

    public bool IsConnected { get; private set; }

    private readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void WS_Connect(string url, string callbackObj);
    [DllImport("__Internal")] private static extern void WS_Send(string msg);
    [DllImport("__Internal")] private static extern void WS_Close();

    public void Connect(string url)
    {
        WS_Connect(url, gameObject.name);
    }

    public void SendText(string json)
    {
        if (IsConnected) WS_Send(json);
    }

    public void Close()
    {
        IsConnected = false;
        WS_Close();
    }

    public void OnWebGLOpen(string _)
    {
        IsConnected = true;
        OnConnected?.Invoke();
    }

    public void OnWebGLMessage(string data) => OnMessage?.Invoke(data);
    public void OnWebGLError(string err) => OnError?.Invoke(err);
    public void OnWebGLClose(string _)
    {
        IsConnected = false;
        OnDisconnected?.Invoke();
    }
#else
    private ClientWebSocket socket;
    private CancellationTokenSource cts;

    public async void Connect(string url)
    {
        Close();
        cts = new CancellationTokenSource();
        socket = new ClientWebSocket();

        try
        {
            await socket.ConnectAsync(new Uri(url), cts.Token);
            IsConnected = true;
            mainThreadQueue.Enqueue(() => OnConnected?.Invoke());
            _ = ReceiveLoop(socket, cts.Token);
        }
        catch (Exception ex)
        {
            IsConnected = false;
            mainThreadQueue.Enqueue(() => OnError?.Invoke(ex.Message));
        }
    }

    private async Task ReceiveLoop(ClientWebSocket ws, CancellationToken token)
    {
        byte[] buffer = new byte[8192];
        var sb = new StringBuilder();

        try
        {
            while (ws.State == WebSocketState.Open && !token.IsCancellationRequested)
            {
                sb.Clear();
                WebSocketReceiveResult result;
                do
                {
                    result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        IsConnected = false;
                        mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke());
                        return;
                    }
                    sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                } while (!result.EndOfMessage);

                string text = sb.ToString();
                mainThreadQueue.Enqueue(() => OnMessage?.Invoke(text));
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            mainThreadQueue.Enqueue(() => OnError?.Invoke(ex.Message));
        }
        finally
        {
            IsConnected = false;
            mainThreadQueue.Enqueue(() => OnDisconnected?.Invoke());
        }
    }

    public async void SendText(string json)
    {
        if (socket == null || socket.State != WebSocketState.Open) return;
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cts.Token);
        }
        catch { }
    }

    public void Close()
    {
        IsConnected = false;
        if (cts != null)
        {
            try { cts.Cancel(); } catch { }
            cts.Dispose();
            cts = null;
        }
        if (socket != null)
        {
            try { socket.Dispose(); } catch { }
            socket = null;
        }
    }
#endif

    private void Update()
    {
        while (mainThreadQueue.TryDequeue(out Action action))
        {
            action?.Invoke();
        }
    }

    private void OnDestroy()
    {
        Close();
    }
}
