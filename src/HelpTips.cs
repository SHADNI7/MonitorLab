using System;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.CompilerServices;
namespace MonitorLab{
 static class HelpTips{
 static readonly ConditionalWeakTable<Form,ToolTip> Tables=new ConditionalWeakTable<Form,ToolTip>();
 public static void Set(Control control,string text){if(control==null||String.IsNullOrWhiteSpace(text))return;Form form=control.FindForm();if(form==null)return;ToolTip tips=Tables.GetValue(form,f=>{var t=new ToolTip{AutoPopDelay=15000,InitialDelay=450,ReshowDelay=150,ShowAlways=true,IsBalloon=false};f.Disposed+=(a,b)=>t.Dispose();return t;});control.AccessibleDescription=text;tips.SetToolTip(control,text);}
 public static void Bind(Control c,string text){Set(c,text);}
 public static int Count(Control root){int n=String.IsNullOrWhiteSpace(root.AccessibleDescription)?0:1;foreach(Control c in root.Controls)n+=Count(c);return n;}
 public static string Explain(string name){string t=(name??"").ToLowerInvariant();
 if(t.Contains("диагностик")||t.Contains("прочитать и проверить"))return "Сравнивает прочитанные режимы Windows и предпочтительный режим монитора. Рекомендации ручные; не меняет Windows, DDC или ICC.";if(t.Contains("фотограф")||t.Contains("фото"))return "Локальный анализ выбранной фотографии и вручную выделенных ROI. Нет сети; кандидаты сетки и ручная разность таймеров не доказательство аппаратного пропуска или задержки.";if(t.Contains("геометр"))return "Одинаковые цифровые шаблоны для двух независимо выбранных экранов. Проверяйте круг, сетку, масштаб и цвет глазами; не компенсирует физический PPI.";if(t.Contains("ips"))return "IPS glow зависит от угла, фиксированные засветы могут иметь другие причины. Смотрите из обычной позиции и при перемещении головы; не измеряет яркость.";if(t.Contains("input lag")||t.Contains("парный таймер"))return "Два экрана показывают общую цифровую метку. Фото внешней камерой даёт лишь приблизительную относительную разницу вывода, не абсолютную задержку." ;if(t.Contains("mprt")||t.Contains("стробирован"))return "MPRT — режим снижения смазывания у поддерживаемого монитора. Включается вручную в OSD; возможны мерцание и меньшая яркость. Программа не создаёт вспышек.";if(t.Contains("abl"))return "ABL автоматически ограничивает яркость при увеличении светлой площади. Проба показывает цифровой белый на разных площадях 6 секунд каждая; не измеряет ниты.";if(t.Contains("near-black"))return "Тёмные цифровые значения 0–13 (около 0–5% шкалы RGB), цветовые участки и статические поля. Проверяйте Black Level, Gamma и RGB Range без подъёма чёрного фона.";if(t.Contains("full / limited")||t.Contains("full/limited"))return "Полный диапазон RGB использует цифровые коды 0–255; ограниченный обычно 16–235. Несовпадение источника и монитора может обрезать тени или сделать их серыми. Тест не меняет диапазон.";
 if(t.Contains("4:4:4"))return "4:4:4 сохраняет цветовую детализацию каждого пикселя. Сравните 1 и 2 px; размытие может также возникать из-за масштабирования и резкости.";
 if(t.Contains("vrр")||t.Contains("vrr")||t.Contains("tearing")||t.Contains("d3d11"))return "VRR — переменная частота обновления экрана. FPS — кадры приложения за секунду, Гц — обновления панели. Present не подтверждает физический VRR. F: статическое поле, T: запрос разрывов при поддержке DXGI.";
 if(t.Contains("hdr"))return "HDR — расширенный динамический диапазон. Нативный scRGB требует активного HDR и поддержки DXGI. Номинальный цифровой сигнал не равен измеренной яркости монитора.";
 if(t.Contains("oled"))return "OLED может менять яркость по площади светлого участка (ABL). Серые поля помогают замечать следы и неравномерность; статические пробы короткие, без искусственного выгорания.";
 if(t.Contains("профил")&&t.Contains("ddc"))return "Локальные Игры / Работа / Ночь хранят яркость и контраст именно этого монитора. Сохранение не применяет настройки. Применение только с подтверждением, исходные значения резервируются.";
 if(t.Contains("ddc/ci")||t.Contains("ddc"))return "DDC/CI — канал чтения и управления монитором через видеоподключение. Поддержка зависит от модели. Опрос не меняет значения; запись только после подтверждения.";
 if(t.Contains("icc"))return "ICC — цветовой профиль Windows, а не настройка яркости на мониторе. Выбор зависит от связанных профилей текущего пользователя. Копия позволяет восстановить исходный профиль.";
 if(t.Contains("снимок")||t.Contains("до / после")||t.Contains("до/после"))return "Снимок — ваши ручные оценки и заметки, привязанные к одному монитору. Сохраняется лишь по кнопке. Не применяет OSD/ICC.";
 if(t.Contains("pdf")||t.Contains("отчёт")||t.Contains("отчет"))return "PDF включает ваши оценки, замечания и рекомендации; До/После сравнивает только явно сохранённые снимки. Это не сертификат и не аппаратное измерение.";
 if(t.Contains("5×5")||t.Contains("5x5"))return "Сетка делит изображение на 25 зон. Оцените участок визуально и сохраните заметки. Проценты аппаратной равномерности не измеряются.";
 if(t.Contains("мастер"))return "Пошаговая визуальная настройка от подготовки до итоговой проверки. Выбирайте тип матрицы по паспорту и меняйте не более одного параметра вручную.";
 if(t.Contains("сетка кадров"))return "Сетка отражает программную последовательность вывода. Пропущенный слот ПО не доказывает аппаратный пропуск кадра монитором.";
 if(t.Contains("светлые детали")||t.Contains("тёмные детали")||t.Contains("градиент sdr"))return "SDR-паттерн цифровых уровней. Слитые детали помогают заметить клиппинг, но не измеряют яркость, гамму или HDR.";
 return "";
 }
 public static void Auto(Control root){foreach(Control c in root.Controls){if(c is Button||c is RoundButton){if(String.IsNullOrWhiteSpace(c.AccessibleDescription))Set(c,Explain(c.Text));}Auto(c);}}
 }
}
