namespace VetKlinik.Services;

// Telefonu veritabanına tek biçimde yazmak için: "05321112233" → "0532 111 22 33".
// JS kapalı olsa bile kayıtlar aynı görünür.
public static class TelefonBicimi
{
    public static string? Bicimle(string? telefon)
    {
        if (string.IsNullOrWhiteSpace(telefon)) return null;

        var rakamlar = new string(telefon.Where(char.IsAsciiDigit).ToArray());
        if (rakamlar.Length != 11) return telefon.Trim(); // beklenmeyen uzunluk: olduğu gibi bırak

        return $"{rakamlar[..4]} {rakamlar[4..7]} {rakamlar[7..9]} {rakamlar[9..]}";
    }
}
