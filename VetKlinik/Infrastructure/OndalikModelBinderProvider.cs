using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace VetKlinik.Infrastructure;

// Ondalık virgül sorunu: uygulamanın kültüründe ondalık ayırıcı ".", binlik ayırıcı ",".
// MVC'nin varsayılan decimal binder'ı binlik ayırıcıya izin verdiği için elle yazılan "4,5" değeri
// sessizce 45 olarak okunurdu. Bu binder binlik ayırıcıyı kabul etmez: "4,5" doğrulama hatası olur, "4.5" çalışır.
// (Tarayıcıdaki <input type="number"> her zaman "." gönderir.)
public class OndalikModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context.Metadata.UnderlyingOrModelType != typeof(decimal)) return null;

        var loggerFactory = context.Services.GetRequiredService<ILoggerFactory>();
        return new DecimalModelBinder(NumberStyles.Float, loggerFactory);
    }
}
