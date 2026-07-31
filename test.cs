using System;
using System.IO.Ports;
class Program {
    static void Main() {
        try {
            var sp = new SerialPort("COM1");
            sp.Open();
            Console.WriteLine("Opened!");
        } catch (Exception ex) {
            Console.WriteLine(ex.GetType().Name);
        }
    }
}
