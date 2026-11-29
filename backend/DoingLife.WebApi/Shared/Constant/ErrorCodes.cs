namespace DoingLife.WebApi.Shared.Constant;

public static class ErrorCodes
{
    public const string InvalidCredentials = "invalid_credentials";
    public const string AccountLocked = "account_locked";
    public const string EmailNotVerified = "email_not_verified";
    public const string AccountUnavailable = "account_unavailable";
    public const string InvalidSession = "invalid_session";
    public const string InvalidToken = "invalid_token";
    public const string EmailAlreadyRegistered = "email_already_registered";
    public const string InvalidDateOfBirth = "invalid_date_of_birth";
    public const string UnderAge = "under_age";
    public const string TermsNotAccepted = "terms_not_accepted";
    public const string WeakPassword = "weak_password";
    public const string FailedProfile = "Failed to Create Profile";
    public const string InvalidName = "invalid_name";
    public const string Conflict = "conflict";
    public const string InvalidRequest = "invalid_request";
    public const string InvalidLanguage = "invalid_language";
    public const string InvalidTimeZone = "invalid_timezone";
    public const string MissingPreferences = "missing_preference";
    public const string EmailExists = "Email_Exists";
    public const string WrongCurrentPassword = "Wrong_Current_Password";
    public const string EmailUnchanged = "email_unchaged";
    public const string EmailNotSent = "Email_not_send";
    public const string PasswordUnchanged = "Password_Unchanged";
    public const string AccountCloseFailed = "account_close_failed";
    public const string UserNotEligible = "user_not_eligible";
    public const string CannotModifySuperAdmin = "cannot_modify_super-admin";
    public const string GrantFailed = "grant_failed";
    public const string RevokeFailed = "revoke_failed";
}