namespace DoctorApp.Models
{
    public static class SiteContentDefaults
    {
        public const string DoctorsPageDescription = "DoctorsPageDescription";
        public const string ServicesPageDescription = "ServicesPageDescription";
        public const string AppointmentPageDescription = "AppointmentPageDescription";
        public const string AppointmentCalendarDescription = "AppointmentCalendarDescription";
        public const string HomeFeature1Title = "HomeFeature1Title";
        public const string HomeFeature1Text = "HomeFeature1Text";
        public const string HomeFeature2Title = "HomeFeature2Title";
        public const string HomeFeature2Text = "HomeFeature2Text";
        public const string HomeFeature3Title = "HomeFeature3Title";
        public const string HomeFeature3Text = "HomeFeature3Text";

        public static readonly IReadOnlyList<SiteContent> Items = new List<SiteContent>
        {
            new() { Key = DoctorsPageDescription, Label = "Опис сторінки лікарів", Text = "Оберіть спеціаліста, перегляньте його досьє та знайдіть зручний час для прийому.", SortOrder = 10 },
            new() { Key = ServicesPageDescription, Label = "Опис сторінки послуг", Text = "Оберіть медичний напрям, перегляньте доступні послуги та одразу перейдіть до онлайн-запису.", SortOrder = 20 },
            new() { Key = AppointmentPageDescription, Label = "Опис сторінки запису на прийом", Text = "Оберіть медичний напрям, а далі зручну послугу, дату, лікаря та вільний час.", SortOrder = 30 },
            new() { Key = AppointmentCalendarDescription, Label = "Опис календаря запису", Text = "Оберіть послугу, день і зручний час прийому у доступного лікаря.", SortOrder = 40 },
            new() { Key = HomeFeature1Title, Label = "Головна: блок 1, заголовок", Text = "Тільки доказова медицина", SortOrder = 50 },
            new() { Key = HomeFeature1Text, Label = "Головна: блок 1, опис", Text = "Фахівці з багаторічним досвідом.", SortOrder = 60 },
            new() { Key = HomeFeature2Title, Label = "Головна: блок 2, заголовок", Text = "Все в одному місці", SortOrder = 70 },
            new() { Key = HomeFeature2Text, Label = "Головна: блок 2, опис", Text = "Консультації, аналізи та обстеження без черг і метушні.", SortOrder = 80 },
            new() { Key = HomeFeature3Title, Label = "Головна: блок 3, заголовок", Text = "Комфорт і сервіс", SortOrder = 90 },
            new() { Key = HomeFeature3Text, Label = "Головна: блок 3, опис", Text = "Зручний онлайн-запис, нагадування про візити та затишна атмосфера.", SortOrder = 100 }
        };

        public static string GetText(string key)
        {
            return Items.FirstOrDefault(item => item.Key == key)?.Text ?? string.Empty;
        }
    }
}
