using Microsoft.AspNetCore.Identity;

namespace PatiCore.Infrastructure;

// Identity mesajları İngilizce geliyordu
public class TurkishIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError()
        => new() { Code = nameof(DefaultError), Description = "Beklenmeyen bir hata oluştu." };

    // kullanıcı adı olarak e-postayı kullanıyoruz, o yüzden ikisi aynı
    public override IdentityError DuplicateUserName(string userName)
        => new() { Code = nameof(DuplicateUserName), Description = $"'{userName}' adresi zaten kayıtlı." };

    public override IdentityError DuplicateEmail(string email)
        => new() { Code = nameof(DuplicateEmail), Description = $"'{email}' adresi zaten kayıtlı." };

    public override IdentityError InvalidUserName(string? userName)
        => new() { Code = nameof(InvalidUserName), Description = "E-posta adresinde Türkçe karakter veya geçersiz bir karakter bulunamaz." };

    public override IdentityError InvalidEmail(string? email)
        => new() { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi giriniz." };

    public override IdentityError PasswordTooShort(int length)
        => new() { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalıdır." };
}
