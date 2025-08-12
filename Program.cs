using System.Net.Security;

namespace Лифт_очередной
{
    public class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Elevator!\n");
            var controller = new ElevatorController(10);
            controller.AppendElevator();
            controller.AppendElevator(2);
            controller.AppendElevator(5);

            var console = new ElevatorControllerCLI(controller);

            console.Initialize();
        }
    }
}
