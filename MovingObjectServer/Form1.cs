using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MovingObjectServer
{
    public partial class Form1 : Form
    {

        private Socket serverSocket;
        private List<Socket> clientSockets = new List<Socket>();
        private byte[] buffer;

        Pen red = new Pen(Color.Red);
        Rectangle rect = new Rectangle(20, 20, 30, 30);
        SolidBrush fillBlue = new SolidBrush(Color.Blue);
        int slide = 10;

        public object RecieveCallback { get; private set; }

        public Form1()
        {
            InitializeComponent();
            StartServer();
            timer1.Interval = 50;
            timer1.Enabled = true;
        }

        private static void ShowErrorDialog(string message)
        {
            MessageBox.Show(message, Application.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void StartServer()
        {
            try
            {
                serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                serverSocket.Bind(new IPEndPoint(IPAddress.Any, 1111));
                serverSocket.Listen(10);
                serverSocket.BeginAccept(AcceptCallback, null);

                Console.WriteLine("Server Started...");
            }
            catch (SocketException ex)
            {
                ShowErrorDialog(ex.Message);
            }
            catch (ObjectDisposedException ar)
            {
                ShowErrorDialog(ar.Message);
            }
        }

        private void AcceptCallback(IAsyncResult ar)
        {
            try
            {
                Socket handler = serverSocket.EndAccept(ar);
                clientSockets.Add(handler);

                buffer = new byte[handler.ReceiveBufferSize];

                handler.BeginReceive(buffer, 0, buffer.Length, SocketFlags.None, ReceiveCallback, handler);

                serverSocket.BeginAccept(AcceptCallback, null);
            }
            catch (SocketException ex)
            {
                ShowErrorDialog(ex.Message);
            }
            catch (ObjectDisposedException exr)
            {
                ShowErrorDialog(exr.Message);
            }
        }

        private void ReceiveCallback(IAsyncResult ar)
        {
            try
            {
                Socket current = (Socket)ar.AsyncState;
                int receivedData = current.EndReceive(ar);

                if (receivedData == 0)
                    return;

                current.BeginReceive(buffer, 0, buffer.Length, SocketFlags.None, ReceiveCallback, current);
            }
            catch (SocketException ex)
            {
                ShowErrorDialog(ex.Message);
            }
            catch (ObjectDisposedException exr)
            {
                ShowErrorDialog(exr.Message);
            }
        }

        private void SendCallback(IAsyncResult ar)
        {
            try
            {
                Socket current = (Socket)ar.AsyncState;
                current.EndSend(ar);
            }
            catch (SocketException ex)
            {
                ShowErrorDialog(ex.Message);
            }
            catch (ObjectDisposedException exr)
            {
                ShowErrorDialog(exr.Message);
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            back();

            rect.X += slide;
            Invalidate();

            string data = $"{rect.X},{rect.Y}";
            byte[] sendData = Encoding.ASCII.GetBytes(data);

            foreach (Socket client in clientSockets.ToList())
            {
                if (client.Connected)
                {
                    client.BeginSend(sendData, 0, sendData.Length, SocketFlags.None, SendCallback, client);
                }
                else
                {
                    clientSockets.Remove(client);
                }
            }
        }

        private void back()
        {
            if (rect.X >= this.Width - rect.Width * 2)
                slide = -10;
            else
            if (rect.X <= rect.Width / 2)
                slide = 10;
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            g.DrawRectangle(red, rect);
            g.FillRectangle(fillBlue, rect);
        }
    }
}
