namespace BlazorMVU.Demo.Examples;

public partial class PasswordForm
{
    // Validation is derived from the model, so it can never be out of date.
    public sealed record Model(string Name, string Password, string Confirmation, bool Submitted)
    {
        public bool PasswordStrongEnough => Password.Length >= 8 && Password.Any(char.IsDigit);
        public bool Mismatch => Confirmation != "" && Confirmation != Password;
        public bool IsValid => Name.Trim() != "" && PasswordStrongEnough && Confirmation == Password;
    }

    public abstract record Msg
    {
        public sealed record NameChanged(string Name) : Msg;
        public sealed record PasswordChanged(string Password) : Msg;
        public sealed record ConfirmationChanged(string Confirmation) : Msg;
        public sealed record Submit : Msg;
    }

    protected override Model Init() => new("", "", "", false);

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        Msg.NameChanged m => model with { Name = m.Name, Submitted = false },
        Msg.PasswordChanged m => model with { Password = m.Password, Submitted = false },
        Msg.ConfirmationChanged m => model with { Confirmation = m.Confirmation, Submitted = false },
        Msg.Submit when model.IsValid => model with { Submitted = true },
        _ => model
    };
}
