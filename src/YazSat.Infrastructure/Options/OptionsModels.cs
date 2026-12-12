namespace YazSat.Infrastructure.Options;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Secret      { get; set; } = "";
    public string Issuer      { get; set; } = "yazsat";
    public string Audience    { get; set; } = "yazsat-users";
    public int ExpirationMinutes { get; set; } = 1440; // 24h
}

public class SmtpOptions
{
    public const string Section = "Smtp";
    public string Host        { get; set; } = "smtp.gmail.com";
    public int    Port        { get; set; } = 587;
    public bool   UseSsl      { get; set; } = false;
    public string Username    { get; set; } = "";
    public string Password    { get; set; } = "";
    public string FromAddress { get; set; } = "noreply@yazsat.com";
    public string FromName    { get; set; } = "YazSat";
}

public class StorageOptions
{
    public const string Section = "Storage";
    public string Provider  { get; set; } = "local"; // local | s3 | azure
    public string BasePath  { get; set; } = "/uploads";
    public string BaseUrl   { get; set; } = "https://cdn.yazsat.com";
    public string BucketName{ get; set; } = "";
    public string AccessKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public string Region    { get; set; } = "eu-west-1";
}
