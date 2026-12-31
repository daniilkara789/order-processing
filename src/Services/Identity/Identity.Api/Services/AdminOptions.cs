namespace Identity.Api.Services
{
    /// <summary>
    /// The first administrator. Not created if the email is empty
    /// </summary>
    public class AdminOptions
    {
        public const string SECTION_NAME = "Admin";

        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
