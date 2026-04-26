using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Polling;
using Telegram.Bot.Types.ReplyMarkups;
using System.Text.RegularExpressions;

namespace TGBot
{
    public class TelegramBot
    {
        private const string BotToken = "Токен"; //не хочу давать токен, генерируйте свой

        private Dictionary<string, List<string>> quotes = new();

        public async Task Run()
        {
            LoadQuotes();

            var botClient = new TelegramBotClient(BotToken);
            using var cts = new CancellationTokenSource();

            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = new[] { UpdateType.Message }
            };

            botClient.StartReceiving(
                OnMessageReceived,
                OnError,
                receiverOptions,
                cts.Token
            );

            var me = await botClient.GetMe();
            Console.WriteLine($"Бот запущен");

            while (Console.ReadKey().Key != ConsoleKey.Escape) { }

            cts.Cancel();
        }

        /// <summary>
        /// Загрузка файла с цитатами
        /// </summary>
        private void LoadQuotes()
        {
            foreach (var line in File.ReadAllLines("quotes.txt"))
            {
                var parts = line.Split('|');
                if (parts.Length < 2) continue;

                if (!quotes.ContainsKey(parts[0]))
                    quotes[parts[0]] = new List<string>();

                quotes[parts[0]].Add(parts[1]);
            }
        }

        private async Task OnMessageReceived(
            ITelegramBotClient botClient,
            Update update,
            CancellationToken cancellationToken)
        {
            if (update.Message?.Text == null)
                return;

            var chatId = update.Message.Chat.Id;
            var text = update.Message.Text.ToLower();

            Console.WriteLine($"[{chatId}] {text}");

            var keyboard = new ReplyKeyboardMarkup(new[]
            {
                new KeyboardButton[] { "Мотивация", "Жизнь", "Философия" }
            })
            {
                ResizeKeyboard = true
            };

            try
            {
                if (text == "/start")
                {
                    await botClient.SendMessage(
                        chatId,
                        "Выбери категорию:",
                        replyMarkup: keyboard,
                        cancellationToken: cancellationToken);
                    return;
                }

                if (Regex.IsMatch(text, "мотивация|давай|ок"))
                    text = "motivation";
                else if (Regex.IsMatch(text, "жизнь"))
                    text = "life";
                else if (Regex.IsMatch(text, "философия|бред"))
                    text = "absurd";

                var quote = GetQuote(text);

                if (quote != null)
                {
                    await botClient.SendMessage(
                        chatId,
                        quote,
                        cancellationToken: cancellationToken);
                }
                else
                {
                    await botClient.SendMessage(
                        chatId,
                        "Нажми кнопку",
                        replyMarkup: keyboard,
                        cancellationToken: cancellationToken);
                }
            }
            catch
            {
                await botClient.SendMessage(chatId, "Ошибка");
            }
        }

        private string GetQuote(string category)
        {
            if (!quotes.ContainsKey(category))
                return null;

            var list = quotes[category];
            return list[new Random().Next(list.Count)];
        }

        private Task OnError(
            ITelegramBotClient botClient,
            Exception exception,
            CancellationToken cancellationToken)
        {
            Console.WriteLine(exception.Message);
            return Task.CompletedTask;
        }
    }
}
