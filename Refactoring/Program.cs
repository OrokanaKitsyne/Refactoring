using System;
using System.Collections.Generic;

class Program
{
    static List<string> subscriptions = new List<string>();

    static void Main()
    {
        while (true)
        {
            Console.WriteLine("\n1 - Добавить подписку");
            Console.WriteLine("2 - Отменить подписку");
            Console.WriteLine("3 - Показать активные подписки пользователя");
            Console.WriteLine("4 - Выход");
            Console.Write("Выберите действие: ");

            string command = Console.ReadLine();

            if (command == "1")
            {
                Console.Write("Введите ID подписки: ");
                string id = Console.ReadLine();

                Console.Write("Введите ID пользователя: ");
                string user = Console.ReadLine();

                Console.Write("Введите тип подписки: ");
                string type = Console.ReadLine();

                if (id == "" || user == "" || type == "")
                {
                    Console.WriteLine("Ошибка: пустые данные.");
                }
                else
                {
                    subscriptions.Add(id + "|" + user + "|" + type + "|Активна");
                    Console.WriteLine("Подписка добавлена.");
                }
            }
            else if (command == "2")
            {
                Console.Write("Введите ID подписки: ");
                string id = Console.ReadLine();

                bool found = false;

                for (int i = 0; i < subscriptions.Count; i++)
                {
                    string[] parts = subscriptions[i].Split('|');
                    if (parts[0] == id)
                    {
                        subscriptions[i] = parts[0] + "|" + parts[1] + "|" + parts[2] + "|Отменена";
                        found = true;
                    }
                }

                if (!found)
                {
                    Console.WriteLine("Подписка не найдена.");
                }
                else
                {
                    Console.WriteLine("Подписка отменена.");
                }
            }
            else if (command == "3")
            {
                Console.Write("Введите ID пользователя: ");
                string user = Console.ReadLine();

                for (int i = 0; i < subscriptions.Count; i++)
                {
                    string[] parts = subscriptions[i].Split('|');
                    if (parts[1] == user && parts[3] == "Активна")
                    {
                        Console.WriteLine(subscriptions[i]);
                    }
                }
            }
            else if (command == "4")
            {
                return;
            }
            else
            {
                Console.WriteLine("Неверная команда.");
            }
        }
    }
}