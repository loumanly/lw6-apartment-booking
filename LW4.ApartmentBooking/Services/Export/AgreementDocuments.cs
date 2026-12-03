using System.Globalization;
using System.Net;
using System.Text;
using LW4.ApartmentBooking.Models;

namespace LW4.ApartmentBooking.Services.Export
{
    // Дані угоди, з яких будується документ (угода + квартира + розрахунок вартості)
    public class AgreementDocumentData
    {
        public string AgreementId { get; set; }
        public AgreementStatus Status { get; set; }
        public string GuestName { get; set; }
        public string GuestPhone { get; set; }
        public int GuestsCount { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public string ApartmentTitle { get; set; }
        public string City { get; set; }
        public string Address { get; set; }
        public ApartmentType ApartmentType { get; set; }
        public PriceBreakdown Price { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime GeneratedAt { get; set; }

        public int Nights => (CheckOut.Date - CheckIn.Date).Days;
    }

    // Product: спільний інтерфейс документів, які створює фабричний метод
    public interface IAgreementDocument
    {
        string Extension { get; }
        string ContentType { get; }
        bool WriteByteOrderMark { get; }   // BOM потрібен, щоб Excel / Блокнот правильно відкрили кирилицю
        string Render(AgreementDocumentData data);
    }

    internal static class Fmt
    {
        private static readonly CultureInfo Ua = CultureInfo.GetCultureInfo("uk-UA");
        public static string Money(decimal value) => value.ToString("N2", Ua) + " грн";
        public static string Date(DateTime value) => value.ToString("dd.MM.yyyy", Ua);
    }

    // ConcreteProduct 1: простий текстовий договір
    public class TextAgreementDocument : IAgreementDocument
    {
        public string Extension => "txt";
        public string ContentType => "text/plain";
        public bool WriteByteOrderMark => true;

        public string Render(AgreementDocumentData d)
        {
            PriceBreakdown p = d.Price;
            var sb = new StringBuilder();
            sb.AppendLine("ДОГОВІР ОРЕНДИ ЖИТЛА № " + d.AgreementId);
            sb.AppendLine(new string('=', 60));
            sb.AppendLine($"Статус:          {d.Status}");
            sb.AppendLine($"Гість:           {d.GuestName}, тел. {d.GuestPhone}, гостей: {d.GuestsCount}");
            sb.AppendLine($"Об'єкт:          {d.ApartmentTitle} ({d.ApartmentType})");
            sb.AppendLine($"Адреса:          {d.City}, {d.Address}");
            sb.AppendLine($"Період:          {Fmt.Date(d.CheckIn)} – {Fmt.Date(d.CheckOut)} ({d.Nights} ноч.)");
            sb.AppendLine(new string('-', 60));
            if (p != null)
            {
                sb.AppendLine($"Ціна за добу:    {Fmt.Money(p.DailyRate)}");
                sb.AppendLine($"Базова вартість: {Fmt.Money(p.BasePrice)}");
                sb.AppendLine($"Знижка {p.DiscountPercent,2} %:     −{Fmt.Money(p.DiscountAmount)}");
                sb.AppendLine($"Прибирання:      {Fmt.Money(p.CleaningFee)}");
                sb.AppendLine($"Сервісний збір:  {Fmt.Money(p.ServiceFee)}");
            }
            sb.AppendLine($"РАЗОМ:           {Fmt.Money(d.TotalPrice)}");
            sb.AppendLine(new string('=', 60));
            sb.AppendLine($"Сформовано: {d.GeneratedAt:dd.MM.yyyy HH:mm} UTC");
            return sb.ToString();
        }
    }

    // ConcreteProduct 2: CSV для Excel (роздільник «;», як у української локалі)
    public class CsvAgreementDocument : IAgreementDocument
    {
        public string Extension => "csv";
        public string ContentType => "text/csv";
        public bool WriteByteOrderMark => true;

        public string Render(AgreementDocumentData d)
        {
            PriceBreakdown p = d.Price ?? new PriceBreakdown();
            var rows = new List<(string Field, string Value)>
            {
                ("Угода", d.AgreementId),
                ("Статус", d.Status.ToString()),
                ("Гість", d.GuestName),
                ("Телефон", d.GuestPhone),
                ("Кількість гостей", d.GuestsCount.ToString()),
                ("Квартира", d.ApartmentTitle),
                ("Тип", d.ApartmentType.ToString()),
                ("Адреса", $"{d.City}, {d.Address}"),
                ("Заїзд", Fmt.Date(d.CheckIn)),
                ("Виїзд", Fmt.Date(d.CheckOut)),
                ("Ночей", d.Nights.ToString()),
                ("Ціна за добу", p.DailyRate.ToString("0.00", CultureInfo.InvariantCulture)),
                ("Базова вартість", p.BasePrice.ToString("0.00", CultureInfo.InvariantCulture)),
                ("Знижка, %", p.DiscountPercent.ToString()),
                ("Знижка, грн", p.DiscountAmount.ToString("0.00", CultureInfo.InvariantCulture)),
                ("Прибирання", p.CleaningFee.ToString("0.00", CultureInfo.InvariantCulture)),
                ("Сервісний збір", p.ServiceFee.ToString("0.00", CultureInfo.InvariantCulture)),
                ("Разом", d.TotalPrice.ToString("0.00", CultureInfo.InvariantCulture))
            };

            var sb = new StringBuilder("Поле;Значення\r\n");
            foreach (var (field, value) in rows)
                sb.Append(Escape(field)).Append(';').Append(Escape(value)).Append("\r\n");
            return sb.ToString();
        }

        private static string Escape(string value)
        {
            value ??= string.Empty;
            return value.IndexOfAny(new[] { ';', '"', '\n' }) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }
    }

    // ConcreteProduct 3: HTML-сторінка договору для перегляду і друку в браузері
    public class HtmlAgreementDocument : IAgreementDocument
    {
        public string Extension => "html";
        public string ContentType => "text/html";
        public bool WriteByteOrderMark => false;

        public string Render(AgreementDocumentData d)
        {
            static string E(string s) => WebUtility.HtmlEncode(s ?? string.Empty);
            PriceBreakdown p = d.Price ?? new PriceBreakdown();

            string Row(string name, string value, bool strong = false) =>
                $"<tr><td>{E(name)}</td><td>{(strong ? "<b>" + E(value) + "</b>" : E(value))}</td></tr>";

            return $$"""
<!DOCTYPE html>
<html lang="uk">
<head>
<meta charset="utf-8">
<title>Договір оренди {{E(d.AgreementId)}}</title>
<style>
  body { font-family: "Segoe UI", Arial, sans-serif; background: #f3f5f8; margin: 0; padding: 32px; color: #1f2933; }
  .doc { max-width: 720px; margin: auto; background: #fff; border-radius: 10px; padding: 28px 36px; box-shadow: 0 2px 10px rgba(0,0,0,.08); }
  h1 { font-size: 22px; margin: 0 0 4px; }
  .sub { color: #66788a; margin-bottom: 18px; }
  .status { display: inline-block; padding: 3px 10px; border-radius: 12px; background: #e3f2e8; color: #1e7b3c; font-weight: 600; font-size: 13px; }
  table { width: 100%; border-collapse: collapse; margin-top: 14px; }
  td { padding: 7px 10px; border-bottom: 1px solid #e6eaef; }
  td:first-child { color: #52606d; width: 45%; }
  h2 { font-size: 16px; margin: 22px 0 0; color: #2b6cb0; }
  .total td { font-size: 17px; border-bottom: none; background: #f0f6ff; }
  .foot { margin-top: 18px; font-size: 12px; color: #8a99a8; }
</style>
</head>
<body>
<div class="doc">
  <h1>Договір оренди житла</h1>
  <div class="sub">№ {{E(d.AgreementId)}} &nbsp; <span class="status">{{E(d.Status.ToString())}}</span></div>
  <h2>Сторони та об'єкт</h2>
  <table>
    {{Row("Гість", d.GuestName)}}
    {{Row("Телефон", d.GuestPhone)}}
    {{Row("Кількість гостей", d.GuestsCount.ToString())}}
    {{Row("Квартира", $"{d.ApartmentTitle} ({d.ApartmentType})")}}
    {{Row("Адреса", $"{d.City}, {d.Address}")}}
    {{Row("Період проживання", $"{Fmt.Date(d.CheckIn)} – {Fmt.Date(d.CheckOut)} ({d.Nights} ноч.)")}}
  </table>
  <h2>Розрахунок вартості</h2>
  <table>
    {{Row("Ціна за добу", Fmt.Money(p.DailyRate))}}
    {{Row("Базова вартість", Fmt.Money(p.BasePrice))}}
    {{Row($"Знижка {p.DiscountPercent} %", "−" + Fmt.Money(p.DiscountAmount))}}
    {{Row("Прибирання", Fmt.Money(p.CleaningFee))}}
    {{Row("Сервісний збір", Fmt.Money(p.ServiceFee))}}
    <tr class="total"><td>Разом до сплати</td><td><b>{{E(Fmt.Money(d.TotalPrice))}}</b></td></tr>
  </table>
  <div class="foot">Сформовано {{d.GeneratedAt:dd.MM.yyyy HH:mm}} UTC · LW7 Factory Method · HtmlDocumentCreator</div>
</div>
</body>
</html>
""";
        }
    }
}
