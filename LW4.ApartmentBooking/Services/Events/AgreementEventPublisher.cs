namespace LW4.ApartmentBooking.Services.Events
{
    // ЛР9. ConcreteSubject: видавець подій угоди.
    // BookingService знає лише цей інтерфейс — додавання нового спостерігача не змінює бізнес-логіку.
    public class AgreementEventPublisher : IAgreementEventSubject
    {
        public const string DisabledObserversKey = "AgreementEvents:DisabledObservers";

        private readonly List<IAgreementObserver> _observers = new();
        private readonly ILogger<AgreementEventPublisher> _logger;

        public AgreementEventPublisher(IEnumerable<IAgreementObserver> observers,
            ILogger<AgreementEventPublisher> logger, IConfiguration configuration = null)
        {
            _logger = logger;

            foreach (IAgreementObserver observer in observers)
                Attach(observer);

            // Спостерігачів можна відписати конфігурацією, не змінюючи код
            string[] disabled = configuration?.GetSection(DisabledObserversKey).Get<string[]>() ?? Array.Empty<string>();
            foreach (IAgreementObserver observer in _observers.Where(o => disabled.Contains(o.Name, StringComparer.OrdinalIgnoreCase)).ToList())
                Detach(observer);
        }

        public IReadOnlyList<IAgreementObserver> Observers => _observers.AsReadOnly();

        public void Attach(IAgreementObserver observer)
        {
            if (!_observers.Contains(observer))
                _observers.Add(observer);
        }

        public void Detach(IAgreementObserver observer)
        {
            _observers.Remove(observer);
        }

        public async Task<IReadOnlyList<ObserverOutcome>> NotifyAsync(AgreementEvent e)
        {
            var outcomes = new List<ObserverOutcome>();

            // Копія списку: спостерігач може відписатися під час розсилки
            foreach (IAgreementObserver observer in _observers.ToList())
            {
                try
                {
                    await observer.UpdateAsync(e);
                    outcomes.Add(new ObserverOutcome(observer.Name, true));
                    _logger.LogInformation("Observer {Observer} обробив подію {Event} угоди {AgreementId}",
                        observer.Name, e.Type, e.AgreementId);
                }
                catch (Exception ex)
                {
                    // Збій одного спостерігача не зриває операцію і не заважає іншим
                    outcomes.Add(new ObserverOutcome(observer.Name, false, ex.Message));
                    _logger.LogWarning(ex, "Observer {Observer} не обробив подію {Event} угоди {AgreementId}",
                        observer.Name, e.Type, e.AgreementId);
                }
            }

            return outcomes;
        }
    }
}
