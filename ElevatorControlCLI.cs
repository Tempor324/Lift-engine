using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Лифт_очередной
{
    public enum Author
    {
        user, UI
    }
    internal class Message(Author a, string val)
    {
        public Author Author { get; set; } = a;
        public string Value { get; set; } = val;
    }
    internal class ElevatorControllerCLI(ElevatorController c)
    {   
        public ElevatorController controller = c;

        private string CommandBuffer { get; set; } = "";
        private Queue<Message> messages = new Queue<Message>(10);

        //не помню синтаксис словаря, позже переделать на него

        //private Dictionary<Direction, string> directToText { get; set; } = 
        //[
        //    <Direction.Up,"Up">

        //];
        //private Dictionary<State, string> stateToText { get; set; } = new Dictionary<State, string>(< State.Stand, "Стоит" >);

        public void UpdateUI()
        {
            Console.Clear();
            PrintElevatorsStatus();
            PrintAvailableLevels();
            PrintRequests();
            PrintCommandLine(); 
        }

        public void Initialize()
        {
            UpdateUI();

            Task.Run(() => CommandReader());
            while (true)
            {
                Thread.Sleep(100);
                UpdateUI();
            }
        }

        private void PrintCommandLine()
        {
            PrintMessages();
            Console.Write($"команда: {CommandBuffer}");
        }

        private void PrintMessages()
        {
            foreach(var message in messages)
            {
                switch (message.Author)
                {
                    case Author.user: Console.Write("--> "); break;
                    case Author.UI: Console.Write("@: ");break;
                }
                Console.WriteLine(message.Value);
            }
        }

        private void PrintRequests()
        {
            Console.WriteLine("Вызовы:");
            foreach (var level in controller.Requests)
            {
                Console.Write($"{level}, ");
            }
            Console.WriteLine("\n");
        }

        private void PrintAvailableLevels()
        {
            Console.WriteLine("Доступные для вызова этажи:");
            foreach (var level in controller.AvailableLevels)
            {
                Console.Write($"{level}, ");
            }
            Console.WriteLine("\n");
        }

        private void PrintElevatorsStatus()
        {
            Console.WriteLine("№ лифта\tэтаж\tстатус\tнаправление\tцели");
            for (int i = 0; i < controller.ElevatorList.Count; i++)
            {
                Console.Write(i + "\t" + controller.ElevatorList[i].Level + "\t");
                switch (controller.ElevatorList[i].CurrentState)
                {
                    case State.Stand: Console.Write("Стоит" + "\t");
                        break;
                    case State.Await:
                        Console.Write("Ожидает" + "\t");
                        break;
                    case State.Move:
                        Console.Write("Движется" + "\t");
                        break;
                    case State.Broken:
                        Console.Write("Неисправен" + "\t");
                        break;
                }
                switch (controller.ElevatorList[i].CurrentDirection)
                {
                    case Direction.Up:
                        Console.Write("Вверх" + "\t");
                        break;
                    case Direction.Down:
                        Console.Write("Вниз" + "\t");
                        break;
                }
                foreach (var level in controller.ElevatorList[i].Targets)
                {
                    Console.Write($"{level}, ");
                }
                //написать стирание двух крайних символов в строке
                Console.WriteLine("\n");
            }
        }

        private async void CommandReader()
        {
            while (true)
            {
                ConsoleKeyInfo c = Console.ReadKey();
                if (c.Key == ConsoleKey.Enter)
                {
                    CreateRequest(CommandBuffer);
                    await Task.Run(()=>CommandHandlerAsync(CommandBuffer));
                    CommandBuffer = "";
                    continue;
                }
                if (c.Key == ConsoleKey.Backspace)
                {
                    if (CommandBuffer.Length != 0)
                        CommandBuffer = CommandBuffer.Remove(CommandBuffer.Length - 1) ?? "";
                    UpdateUI();
                    continue;
                }
                CommandBuffer += c.KeyChar;
            }
        }

        private void CreateRequest(string val)
        {
            var mes = new Message (Author.user, val);
            messages.Enqueue(mes);
        }

        private void CreateResponce(string val)
        {
            var mes = new Message(Author.UI, val);
            messages.Enqueue(mes);
        }

        private async void CommandHandlerAsync(string command)
        {
            //команды: вызвать лифт снаружи, изнутри, помощь
            List<string> args = command.Split(" ").ToList();
            switch (args[0])
            {
                case "help":
                    CreateResponce("Список доступных команд:\n - call out | {liftNum} {level} \n\t вызов лифта снаружи на нужный этаж (call out 4) либо конкретного лифта на этаж (call 2 4)");
                    break;
                case "call":
                    if (args.Count != 3)
                    {
                        CreateResponce($"Нарушение синтаксиса запроса");
                    }
                    //if (args[1] != "out" && ) //позже буду делать проверку на дебила
                    if (args[1] == "out")
                    {
                        await controller.CallAsync(Convert.ToInt32(args[2]));
                        CreateResponce($"Вызов на этаж{Convert.ToInt32(args[2])} успешно осуществлён");
                    }
                    if (args[1] != "out")
                    {
                        await controller.ElevatorList[Convert.ToInt32(args[1])].CallAsync(Convert.ToInt32(args[2]));
                        CreateResponce($"Вызов на этаж{Convert.ToInt32(args[2])} лифта {args[1]} успешно осуществлён");
                    }
                    break;
            }
        }
    }
}
