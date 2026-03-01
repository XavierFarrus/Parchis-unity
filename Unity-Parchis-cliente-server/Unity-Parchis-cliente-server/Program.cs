using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Handshake
{
    internal class Program
    {
        static List<string> coloresDisponibles;
        static Dictionary<string, string> coloresAsignados;
        static Random rnd = new Random();

        static void ResetColores()
        {
            coloresDisponibles = new List<string>()
            {
                "Rojo",
                "Azul",
                "Verde",
                "Amarillo"
            };

            coloresAsignados = new Dictionary<string, string>();

            Console.WriteLine("Colores reiniciados");
        }

        static void Main(string[] args)
        {
            int MyPort = 11000;

            ResetColores();

            TcpListener Server = new TcpListener(IPAddress.Any, MyPort);
            Server.Start();
            Console.WriteLine($"Servidor iniciado en puerto {MyPort}");

            TcpClient Client = Server.AcceptTcpClient();
            Console.WriteLine("Cliente conectado");

            NetworkStream stream = Client.GetStream();

            // Leer nombre
            byte[] nameBuffer = new byte[256];
            int nameBytes = stream.Read(nameBuffer, 0, nameBuffer.Length);
            string clientName = Encoding.Unicode.GetString(nameBuffer, 0, nameBytes);

            while (true)
            {
                byte[] requestBuffer = new byte[256];
                int requestBytes = stream.Read(requestBuffer, 0, requestBuffer.Length);

                if (requestBytes == 0)
                    break;

                string request = Encoding.Unicode.GetString(requestBuffer, 0, requestBytes);
                Console.WriteLine("Petición: " + request);

                // 🔥 SI ES RESET
                if (request == "RESET")
                {
                    ResetColores();

                    byte[] ok = Encoding.Unicode.GetBytes("RESET_OK");
                    stream.Write(ok, 0, ok.Length);
                    continue;
                }

                string jugadorID = request.Replace("GET_COLOR_", "");
                string respuesta;

                if (coloresAsignados.ContainsKey(jugadorID))
                {
                    respuesta = coloresAsignados[jugadorID];
                }
                else
                {
                    if (coloresDisponibles.Count > 0)
                    {
                        int index = rnd.Next(coloresDisponibles.Count);
                        string color = coloresDisponibles[index];

                        coloresDisponibles.RemoveAt(index);
                        coloresAsignados.Add(jugadorID, color);

                        respuesta = color;
                    }
                    else
                    {
                        respuesta = "SIN_COLORES";
                    }
                }

                byte[] responseBytes = Encoding.Unicode.GetBytes(respuesta);
                stream.Write(responseBytes, 0, responseBytes.Length);
            }

            stream.Close();
            Client.Close();
        }
    }
}