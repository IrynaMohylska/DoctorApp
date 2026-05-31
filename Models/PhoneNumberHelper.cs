namespace DoctorApp.Models
{
    public static class PhoneNumberHelper
    {
        public static string Format(string? phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                return "-";
            }

            var digits = new string(phoneNumber.Where(char.IsDigit).ToArray());

            if (digits.Length == 10 && digits.StartsWith("0"))
            {
                digits = "38" + digits;
            }

            if (digits.Length == 12 && digits.StartsWith("380"))
            {
                return $"+380 ({digits.Substring(3, 2)}) {digits.Substring(5, 3)}-{digits.Substring(8, 2)}-{digits.Substring(10, 2)}";
            }

            return phoneNumber;
        }
    }
}
