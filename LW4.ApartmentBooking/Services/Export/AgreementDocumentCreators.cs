using System.Text;

namespace LW4.ApartmentBooking.Services.Export
{
    // Результат експорту, який контролер віддає як файл
    public class ExportedDocument
    {
        public string FileName { get; set; }
        public string ContentType { get; set; }
        public byte[] Content { get; set; }
        public string Format { get; set; }
        public string DocumentType { get; set; }
    }

    // Creator: оголошує фабричний метод CreateDocument() і містить спільний алгоритм експорту.
    // Сам Creator не знає, який саме документ буде створено, — це вирішують підкласи.
    public abstract class AgreementDocumentCreator
    {
        public abstract string Format { get; }
        public abstract string Description { get; }

        // Фабричний метод (Factory Method)
        protected abstract IAgreementDocument CreateDocument();

        // Бізнес-операція Creator'а: працює лише з абстракцією IAgreementDocument
        public ExportedDocument Export(AgreementDocumentData data)
        {
            ArgumentNullException.ThrowIfNull(data);

            IAgreementDocument document = CreateDocument();
            string text = document.Render(data);

            byte[] body = Encoding.UTF8.GetBytes(text);
            byte[] content = document.WriteByteOrderMark
                ? Encoding.UTF8.GetPreamble().Concat(body).ToArray()
                : body;

            return new ExportedDocument
            {
                FileName = $"agreement-{data.AgreementId}.{document.Extension}",
                ContentType = document.ContentType + "; charset=utf-8",
                Content = content,
                Format = Format,
                DocumentType = document.GetType().Name
            };
        }
    }

    // ConcreteCreator 1
    public class TextDocumentCreator : AgreementDocumentCreator
    {
        public override string Format => "txt";
        public override string Description => "Текстовий договір (.txt)";
        protected override IAgreementDocument CreateDocument() => new TextAgreementDocument();
    }

    // ConcreteCreator 2
    public class CsvDocumentCreator : AgreementDocumentCreator
    {
        public override string Format => "csv";
        public override string Description => "Таблиця для Excel (.csv, роздільник «;»)";
        protected override IAgreementDocument CreateDocument() => new CsvAgreementDocument();
    }

    // ConcreteCreator 3
    public class HtmlDocumentCreator : AgreementDocumentCreator
    {
        public override string Format => "html";
        public override string Description => "HTML-сторінка для перегляду і друку";
        protected override IAgreementDocument CreateDocument() => new HtmlAgreementDocument();
    }
}
