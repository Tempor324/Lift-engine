using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Лифт_очередной
{
    public class ElevatorController
    {
        public List<Elevator> ElevatorList { get; private set; } = [];
        public HashSet<int> AvailableLevels { get; private set; } = [];
        public HashSet<int> Requests { get; private set; } = [];

        public ElevatorController(HashSet<int> availableLevels) => AvailableLevels = availableLevels;

        public ElevatorController(int maxLevel)
        {
            for (int i = 0; i <= maxLevel; i++) { AvailableLevels.Add(i); }
        }

        public ElevatorController(int minlevel, int maxlevel)
        {
            for (int i = minlevel; i <= maxlevel; i++) { AvailableLevels.Add(i); }
        }

        public void AppendElevator(int currentLevel = 0)
        {
            if (AvailableLevels.Contains(currentLevel))
                ElevatorList.Add(new Elevator(this, currentLevel));
            else
                throw new Exception("This level aren`t available");
        }


        public void AllowLevel(int level)
        {
            AvailableLevels.Add(level);
        }

        public void DisallowLevel(int level)
        {
            AvailableLevels.Remove(level);
        }

        /// <summary>
        /// принимает вызов на этаж извне лифтов, асинхронно отправляет задачи лифтам на передвижение
        /// </summary>
        /// <param name="level"></param>
        /// <returns></returns>
        public async Task CallAsync(int level)
        {
            if (!AvailableLevels.Contains(level) || Requests.Contains(level)) //проверка на случай спама запросов на один этаж
                return;
            Requests.Add(level);
            await NavigateElevatorAsync();
        }

        /// <summary>
        /// для каждого вызова асинхронно отправляет вызов ближайшим лифтам (в т.ч. по пути следования)
        /// </summary>
        /// <returns></returns>
        public async Task NavigateElevatorAsync()
        {
            foreach (var request in Requests)
            {
                Elevator? nearest = GetNearestElevator(request);
                if (nearest == null)
                    continue;
                await nearest.CallAsync(request);
            }
        }

        private Elevator GetNearestElevator(int level)
        {
            List<Elevator> Elevators = ElevatorList.FindAll(elev => elev.CurrentState == State.Stand);
            if (Elevators.Count == 0)
            {
                Elevators = ElevatorList.FindAll(elev => ((elev.CurrentDirection == Direction.Up && level > elev.Level) || (elev.CurrentDirection == Direction.Down && level < elev.Level))
                                                            && elev.CurrentState != State.Broken);
                //если нет лифта - повторный поиск после получения запроса на задачи после остановки лифта
            }
            if (Elevators == null)
            {
                return null;
            }
            Elevator nearest = Elevators[0];
            for (int i = 1; i < Elevators.Count; i++)
            {
                if (Math.Abs(nearest.Level - level) > Math.Abs(Elevators[i].Level - level))
                {
                    nearest = Elevators[i];
                }
            }
            return nearest;
        }
    }

    public enum Direction
    {
        Up = 1,
        Down = -1,
    }
    public enum State
    {
        Move,
        Stand,
        Await,
        Broken
    }

    public class Elevator(ElevatorController parent, int level = 0)
    {
        //public string Id { get; set; } = id;
        public int Level
        {
            get => level; 
            private set
            {
                if (parentController.AvailableLevels.Max() < value || parentController.AvailableLevels.Min() > value)
                {
                    CurrentState = State.Broken;
                    throw new Exception("danger! trying escape from building!");
                }
                level = value;
            }
        }
        public HashSet<int> Targets { get; private set; } = [];
        public Direction CurrentDirection { get; private set; } = Direction.Up;
        public State CurrentState { get; private set; } = State.Stand;

        private ElevatorController parentController = parent;
        private int level = level;

        public async Task CallAsync(int level)
        {
            if (!parentController.AvailableLevels.Contains(level))
                return;
            Targets.Add(level);
            if (CurrentState == State.Stand)
            {
                await Task.Run(() => Move());
            }
        }

        private void Move()
        {

            while (true)
            {
                if (CurrentState == State.Broken)
                    return;
                if (Targets.Contains(Level))
                {
                    Await();
                }
                if (Targets.Count == 0)
                {
                    CurrentState = State.Stand;
                    parentController.NavigateElevatorAsync();
                    return;
                }
                CurrentState = State.Move;
                CurrentDirection = Level > Targets.FirstOrDefault() ? Direction.Down : Direction.Up; //ошибка: лифт должен двигаться в одном направлении до упора, здесь же риск отвлечения
                Thread.Sleep(2000);
                Level += (int)CurrentDirection;
            }

        }

        private void Await()
        {
            Targets.Remove(Level);
            parentController.Requests.Remove(Level);
            CurrentState = State.Await;
            Thread.Sleep(3000);
            return;
        }
    }
}
