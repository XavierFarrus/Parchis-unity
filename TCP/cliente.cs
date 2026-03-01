using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnityTcpClient : MonoBehaviour
{
    [Header("Server")]
    public string serverIP = "127.0.0.1";
    public int serverPort = 11000;
    public string clientName = "UnityClient";

    [Header("UI Outputs")]
    public TMP_Text output1;
    public TMP_Text output2;
    public TMP_Text output3;
    public TMP_Text output4;

    [Header("Buttons")]
    public Button button1;
    public Button button2;
    public Button button3;
    public Button button4;

    [Header("Refresh")]
    public Button refreshButton;

    TcpClient client;
    NetworkStream stream;
    CancellationTokenSource cts;
    ConcurrentQueue<string> mainQueue = new ConcurrentQueue<string>();
    bool connected = false;

    int jugadorActual = -1;

    void Start()
    {
        // Asignar botones de jugador
        button1.onClick.AddListener(() => OnButtonClicked(1));
        button2.onClick.AddListener(() => OnButtonClicked(2));
        button3.onClick.AddListener(() => OnButtonClicked(3));
        button4.onClick.AddListener(() => OnButtonClicked(4));

        // Botón de refresh
        if (refreshButton != null)
            refreshButton.onClick.AddListener(OnRefreshClicked);
    }

    async void OnButtonClicked(int jugador)
    {
        jugadorActual = jugador;

        if (!connected)
            await ConnectAsync();

        if (connected)
            await SendAsync("GET_COLOR_" + jugador);
    }

    async void OnRefreshClicked()
    {
        if (connected)
            await SendAsync("RESET");
    }

    async Task ConnectAsync()
    {
        cts = new CancellationTokenSource();
        client = new TcpClient();

        try
        {
            await client.ConnectAsync(IPAddress.Parse(serverIP), serverPort);
            stream = client.GetStream();
            connected = true;

            byte[] nameBytes = Encoding.Unicode.GetBytes(clientName);
            await stream.WriteAsync(nameBytes, 0, nameBytes.Length);

            _ = ReceiveLoopAsync(cts.Token);
        }
        catch (Exception ex)
        {
            Debug.Log("Error conexión: " + ex.Message);
        }
    }

    async Task SendAsync(string message)
    {
        if (stream != null && stream.CanWrite)
        {
            byte[] data = Encoding.Unicode.GetBytes(message);
            await stream.WriteAsync(data, 0, data.Length);
        }
    }

    async Task ReceiveLoopAsync(CancellationToken token)
    {
        byte[] buffer = new byte[2048];

        while (!token.IsCancellationRequested)
        {
            int bytes = await stream.ReadAsync(buffer, 0, buffer.Length, token);
            if (bytes == 0)
                break;

            string msg = Encoding.Unicode.GetString(buffer, 0, bytes);
            mainQueue.Enqueue(msg);
        }
    }

    void Update()
    {
        while (mainQueue.TryDequeue(out var msg))
        {
            if (msg == "RESET_OK")
            {
                // Limpiar textos
                output1.text = "";
                output2.text = "";
                output3.text = "";
                output4.text = "";

                // Reactivar botones
                button1.interactable = true;
                button2.interactable = true;
                button3.interactable = true;
                button4.interactable = true;

                return;
            }

            // Actualizar el texto del jugador correspondiente y desactivar botón
            if (jugadorActual == 1)
            {
                output1.text = msg;
                button1.interactable = false;
            }
            else if (jugadorActual == 2)
            {
                output2.text = msg;
                button2.interactable = false;
            }
            else if (jugadorActual == 3)
            {
                output3.text = msg;
                button3.interactable = false;
            }
            else if (jugadorActual == 4)
            {
                output4.text = msg;
                button4.interactable = false;
            }
        }
    }

    void OnApplicationQuit()
    {
        try { cts?.Cancel(); } catch { }
        try { stream?.Close(); } catch { }
        try { client?.Close(); } catch { }
    }
}