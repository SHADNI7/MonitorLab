using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MonitorLab {
 sealed class Guidance {
  public string OSD, Target, Actions, Extra;
  public Guidance(string osd,string target,string actions,string extra){OSD=osd;Target=target;Actions=actions;Extra=extra;}
  public static readonly string Preparation=
   "1. Подготовьте монитор\n"+
   "Дайте экрану прогреться 15–30 минут. Сядьте прямо перед ним на рабочем расстоянии. Используйте привычное стабильное освещение без бликов; для поиска неравномерности можно приглушить свет.\n\n"+
   "2. Выберите нейтральный режим SDR\n"+
   "В меню монитора (OSD) выберите Standard / sRGB, если такой режим подходит вашей задаче. Запишите исходные значения. Для нейтральной проверки временно отключите HDR в Windows, «Ночной свет», фильтр синего света, динамический контраст и автоматическую яркость; при наличии — усиление теней/локальное затемнение, если эти функции меняют паттерн. Не выключайте их постоянно, если они вам нужны.\n\n"+
   "3. Не смешивайте настройки\n"+
   "Brightness / Backlight — общая светимость экрана; Black Level — уровень теней; Contrast — светлые градации; Gamma — средние тона. Названия и направления регулировок могут отличаться. Меняйте по одному параметру на шаг и перечитывайте тест.\n\n"+
   "4. Порядок проверки\n"+
   "Яркость подсветки → уровень чёрного → уровень белого → гамма → серый / цветовая температура → цветовые переходы и полосы → равномерность, мерцание и пиксели → чёткость и текст → движение, VA-переходы и сетка кадров → при необходимости локальный микроузор (не измерение Hz). После изменения цвета повторите тесты теней и светов.\n\n"+
   "5. Чего программа не обещает\n"+
   "Это визуальная проверка SDR (8 бит на канал), не аппаратная калибровка. Точная яркость в кд/м², цветовая температура, ΔE, гамма, охват, герцовка и задержка требуют измерительного оборудования. Программа не меняет параметры Windows, ICC, видеокарты или монитора. Открывайте полноэкранный паттерн и закрывайте подсказку H для чистого изображения.";
  public static readonly Guidance[] All = {
   new Guidance("Black Level / уровень чёрного; Shadow Boost, Black Equalizer. При массовом отсечении проверьте HDMI Black Level / RGB Range.",
    "Фон 0 остаётся чёрным; в варианте 0–15 различаются близкие тёмные значения. Первые 1–3 могут быть едва заметны.",
    "Если 8–15 сливаются с 0 — осторожно повысьте уровень чёрного/видимость теней на один шаг. Если фон стал серым — уменьшите этот параметр. «Brightness / Backlight» используйте для общей яркости, не для искусственного подъёма теней.",
    "Если отдельной настройки нет, вернитесь к нейтральному режиму. При массовом отсечении проверьте соответствие диапазонов RGB на источнике и мониторе; названия HDMI Low/Normal/High зависят от модели. Не выставляйте любой из них вслепую."),
   new Guidance("Contrast / контраст; Brightness / Backlight отдельно.",
    "В 240–255 квадрат 255 совпадает с фоном. 240–250 заметно темнее; 251–254 могут отличаться очень слабо.",
    "Если несколько светлых квадратов слились с белым — уменьшайте Contrast по одному шагу и повторяйте тест. Если детали видны, но белый слепит — уменьшите подсветку, а не контраст. Оставьте минимально нужное изменение.",
    "Используйте 192–255, если отсечено много света. Динамический контраст и HDR могут менять результат; это SDR-тест."),
   new Guidance("Gamma / гамма (обычно OSD 2,2 для SDR).",
    "Вариант 2,2: с расстояния или при лёгком прищуривании левая шахматная область и правый серый кажутся примерно одинаковыми по яркости.",
    "Если сплошной серый справа темнее узора — средние тона слишком тёмные, попробуйте меньшую гамму. Если справа светлее — большую. Меняйте один шаг, возвращайтесь к 2,2 и сравнивайте снова.",
    "Gamma 1/2/3 не обязательно означают конкретные значения: проверяйте визуально или в руководстве. Не подгоняйте подсветку вместо гаммы. Паттерн требует родного разрешения, оценка приблизительная."),
   new Guidance("Standard / sRGB, Gamma; Color Temp / RGB Gain при цветном оттенке.",
    "Плавный серый меняется последовательно от чёрного к белому, без заметного окраса; в режиме 16 ступеней полосы намеренно видны.",
    "Если серый краснит, зеленит или синит — сначала выберите нейтральный Color Temp / sRGB. При наличии RGB Gain уменьшите преобладающий канал на один шаг. Если только полосы — отключите усилители контраста, проверьте диапазон/глубину выхода и повторите тест.",
    "Не корректируйте все RGB-каналы одновременно. Этот паттерн 8-битный: тонкие ступени сами по себе не доказывают дефект матрицы."),
   new Guidance("Picture Mode, Color / Saturation; Contrast, только затем RGB Gain.",
    "Каждый канал ярче от левого края к правому, без широких одинаковых полос. Радуга не обрывается внезапными скачками.",
    "Если обычные цвета слишком насыщены — попробуйте sRGB/Standard или немного снизьте Color/Saturation. Если середина или конец градиента сливаются — проверьте Contrast и нейтральный режим. Если цвета тусклые, не повышайте насыщенность до максимума: сравните стандартный режим.",
    "Сами RGB-полосы не дают измерения цветового охвата или насыщенности. Корректность sRGB и ΔE доказывается колориметром."),
   new Guidance("Режим Standard; Uniformity Compensation, только если поддерживается; Local Dimming сравнивайте при заметных ореолах.",
    "Белый и серый выглядят примерно одинаково по площади; нет заметного неподвижного пятна или оттенка, мешающего обычному использованию.",
    "Смотрите прямо, затем слегка измените угол. Если засвет меняется — это может быть эффект угла обзора. Если пятно остаётся, проверьте на 50%, 20%, 5% серого. Установите комфортную подсветку; сравните компенсацию равномерности, если есть.",
    "Не давите на панель и не пытайтесь исправить локальное пятно общей гаммой/RGB. OLED может изменять яркость полной белой заливки, а IPS glow — зависеть от угла."),
   new Guidance("Меню монитора не требуется; очистка только по инструкции производителя.",
    "На однотонных красной, зелёной, синей, белой и чёрной заливках нет постоянных посторонних точек.",
    "Осмотрите экран с близкого расстояния. Если точка видна только на определённом фоне — запомните её координату. Переключите цвета, проверьте, остаётся ли точка в том же месте. Убедитесь, что это не пыль.",
    "Приложение не чинит пиксели и не запускает мигание. Не нажимайте на матрицу. При подтверждённом дефекте сверяйтесь с условиями гарантии производителя."),
   new Guidance("Sharpness / резкость; разрешение и режим 1:1 / Just Scan.",
    "Линии 1 px и сетка имеют ровную толщину, мелкий текст чёткий; нет лишних светлых или тёмных ореолов.",
    "Выберите родное разрешение монитора вручную. Если линии размыты, проверьте масштабирование сигнала и Overscan: нужен полный кадр 1:1. Если появились двойные контуры/ореолы — уменьшайте Sharpness по одному шагу до нейтральной картинки.",
    "Не обязательно ставить резкость на 0: нейтральное значение зависит от модели. Масштабирование Windows не «лечит» обработку изображения в мониторе."),
   new Guidance("Overdrive / Response Time; при необходимости частота в Windows → Доп. параметры дисплея.",
    "При слежении взглядом объект читается, нет яркого обратного ореола и явно длинного шлейфа.",
    "Начните со среднего режима Overdrive. Если тёмный шлейф заметен — попробуйте следующий более сильный режим. Если появился светлый/тёмный инверсный ореол — уменьшите его. Проверьте 180/430/800 px/с и вариант трёх дорожек разной скорости; не ставьте «Extreme» автоматически.",
    "Движение зависит от частоты кадров, таймеров Windows, нагрузки и технологии панели. Это визуальное сравнение, не замер мс, Hz или FPS. Указанные скорости — скорости паттерна."),
   new Guidance("Color Temp / цветовая температура; Normal / Warm / sRGB, RGB Gain если доступно.",
    "Нейтрально-серые и белые участки не выглядят явно жёлтыми, синими, зелёными или розовыми. Тёплая/холодная плитки только ориентиры оттенка.",
    "Выключите «Ночной свет» и фильтр синего света на время проверки. Начните с нейтрального режима / заявленных 6500 K. Если белый слишком синий — выберите более тёплый режим; если явно жёлтый — более холодный. Если явно зеленит или краснит, аккуратно уменьшите соответствующий RGB Gain.",
    "6500 K — распространённый ориентир SDR, но глаз адаптируется к окружению. Рисованные образцы не соответствуют измеренным K; точную белую точку можно определить только датчиком."),
   new Guidance("Brightness / Backlight / Luminance — общая яркость подсветки.",
    "Белая имитация страницы читается без щурения; серое поле комфортно в вашем обычном освещении. Яркость не должна казаться источником ослепляющего света.",
    "Откройте вариант «Страница» и оцените чтение. Если слишком ярко — уменьшите Brightness/Backlight на один шаг; если сложно различать текст при обычном освещении — немного увеличьте. Сравните белый и серый, не регулируя Contrast или Gamma вместо подсветки.",
    "Нет одной правильной цифры яркости для любого монитора. У разных дисплеев шкалы не сопоставимы; кд/м² измеряются датчиком. Автоматическая яркость и OLED ABL могут менять светимость."),
   new Guidance("Настройка монитора не требуется. Windows → Доп. параметры дисплея показывает ОС-частоту, но это отдельные данные.",
    "В идеальном программном ритме подсвеченные клеточки на фотографии с длинной выдержкой образуют последовательный след. Показатель Paint/с относится к вызовам рисования MonitorLab.",
    "Выберите 30 или 60 слотов/с, закрепите камеру, попробуйте выдержку около 0,3–1 с в ручном режиме и сфотографируйте экран. M скрывает программные счётчики. Если есть пропуски или повторения, сравните несколько фото и показатели пропущенных слотов; снизьте нагрузку/попробуйте 30.",
    "Windows Forms не гарантирует синхронизацию с развёрткой или Present. Пропуски клеток могут быть вызваны приложением, композитором, камерой и выдержкой; это не подтверждение Frame Skipping монитора. Скриншот не заменяет фото."),
   new Guidance("Brightness / Backlight, при наличии Flicker Free; для OLED сохраняйте Pixel Shift / Panel Care. Настройки панели по инструкции.",
    "На статическом сером поле глазом не должно быть неприятного мерцания; камера может показать горизонтальные полосы даже при нормальном экране.",
    "Проверьте несколько уровней серого и комфортной подсветки. Запишите камерой в замедлении при стабильном внешнем свете; исключите мерцание ламп и автоэкспозицию. В локальном варианте нажмите P только если хотите запустить плавное изменение небольшого участка: 0,5 Гц, ±5 RGB.",
    "Приложение не создаёт интенсивного полноэкранного мигания и не определяет PWM/ШИМ, её частоту или процент пульсаций. Камера/выдержка могут давать артефакты. Если дискомфорт — остановите P или Esc."),
   new Guidance("Picture Mode / sRGB, Color/Saturation, Contrast; обработка градиентов.",
    "В первом образце восемь чистых цифровых цветов; в плавных тёмных/светлых градиентах нет широких неожиданных полос. Режимы 16 и 64 ступени намеренно ступенчатые.",
    "Если насыщенные полосы неестественны — попробуйте Standard/sRGB или меньше Saturation. Если выцветают/сливаются яркие градации — проверьте Contrast. Если в плавных градиентах видны резкие ступени — отключите усиление контраста, проверьте диапазон и глубину сигнала.",
    "Палитра оригинальная диагностическая, не официальный SMPTE-сигнал. Точный охват/ΔE измеряет колориметр; 8-битные паттерны сами по себе не доказывают ограничение панели."),
   new Guidance("Overdrive / Response Time, нейтральный режим изображения. Особенно актуально для VA, но применимо к любой панели.",
    "В тёмных переходах 0/0/0 → 24/24/24 и отдельных R/G/B прямоугольник читается на фоне без явно длинного хвоста и обратного ореола.",
    "Сравните тёмные и обратные переходы, затем красный, зелёный, синий и светлые. Начните со среднего Overdrive; длинный шлейф — шаг выше, яркий/тёмный обратный ореол — шаг ниже. Сравните при обычной и разной скорости; не меняйте HDR/гамму вместе с Overdrive.",
    "Это субъективная проверка движения, а не измерение GtG, VA black smearing в миллисекундах или фактической частоты. Камера/выдержка/таймер могут давать артефакты."),
   new Guidance("Родное разрешение, режим 1:1, Sharpness; Windows → Система → Дисплей → Масштаб/ClearType.",
    "Текст задан размерами 9–32 физических пикселя; в 1 px полосах и рамке нет неожиданных двойных контуров, полосы равномерные.",
    "Если мелкий текст мылится — проверьте родное разрешение и отсутствие overscan/масштабирования сигнала. Ореолы — уменьшите избыточную резкость. Сравните обычный текст, запрошенный ClearType и без сглаживания. Информация Windows о DPI есть в «Дисплей».",
    "RGB/BGR полосы — лишь цифровой рисунок 1 px, не определение физического порядка субпикселей. GDI и технологические особенности матрицы могут изменять сглаживание. Программа не меняет масштаб Windows или ClearType."),
   new Guidance("Не требуется настройка. Только добровольная проверка небольшого статического микроузора.",
    "Смотрим на небольшой участок: 1–2 px шахматка или линии; он не анимируется программой и не занимает полный экран.",
    "По умолчанию поле серое. Если хотите проверить — нажмите I, ненадолго осмотрите участок. Сравните 1 px и 2 px, вертикальные и горизонтальные линии. I скрывает рисунок, H тоже его отключает, Esc выходит.",
    "Некоторые панели могут мерцать на мелких статических узорах из-за инверсии. Не смотрите долго; при дискомфорте сразу I/Esc. Приложение не определяет схему инверсии, не генерирует интенсивное мигание и не измеряет частоту.")
  };
  public static string Full(int id){Guidance g=All[Math.Max(0,Math.Min(All.Length-1,id))];return "ЧТО НАСТРАИВАТЬ\n"+g.OSD+"\n\nКАК ВЫГЛЯДИТ ХОРОШИЙ РЕЗУЛЬТАТ\n"+g.Target+"\n\nЕСЛИ НЕ ТАК\n"+g.Actions+"\n\nВАЖНО\n"+g.Extra;}
 }
 sealed class GuideDialog:Form {
  public GuideDialog(Palette p,float s,string head,string copy){Text="MonitorLab · "+head;StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.Sizable;BackColor=p.Bg;AutoScaleMode=AutoScaleMode.None;MinimizeBox=false;MaximizeBox=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
   Screen a=Screen.PrimaryScreen; Size=new Size(Math.Min(a.WorkingArea.Width-36,(int)(815*s)),Math.Min(a.WorkingArea.Height-35,(int)(710*s)));MinimumSize=new Size(500,370);
   Label heading=new Label{Text=head,Font=Art.Font(22*s,FontStyle.Bold),ForeColor=p.Text,AutoSize=false};Controls.Add(heading);
   Panel body=new Panel{AutoScroll=true,BackColor=p.Card};Controls.Add(body);var fields=new List<Label>();
   foreach(string para in copy.Split(new[]{"\n\n"},StringSplitOptions.RemoveEmptyEntries)){int br=para.IndexOf('\n');string section=br>=0?para.Substring(0,br):"",text=br>=0?para.Substring(br+1):para;
    if(section.Length>0){var h=new Label{Text=section,Font=Art.Font(15*s,FontStyle.Bold),ForeColor=p.Accent,AutoSize=false,UseMnemonic=false};fields.Add(h);body.Controls.Add(h);}
    var l=new Label{Text=text,Font=Art.Font(15*s),ForeColor=p.Text,AutoSize=false,UseMnemonic=false};fields.Add(l);body.Controls.Add(l);
   }
   RoundButton close=new RoundButton("Понятно",true){P=p,S=s};close.Click+=(x,y)=>Close();Controls.Add(close);CancelButton=close;AcceptButton=close;
   Action layout=()=>{int m=(int)(18*s),h=(int)(42*s);heading.SetBounds(m,m,ClientSize.Width-m*2,(int)(36*s));body.SetBounds(m,m+(int)(48*s),ClientSize.Width-m*2,Math.Max(50,ClientSize.Height-m*3-(int)(48*s)-h));body.AutoScrollPosition=Point.Empty;int x=(int)(15*s),w=Math.Max(30,body.Width-SystemInformation.VerticalScrollBarWidth-2*x),yy=(int)(16*s);foreach(var l in fields){int th=TextRenderer.MeasureText(l.Text,l.Font,new Size(w,4000),TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl).Height+(int)(5*s);l.SetBounds(x,yy,w,th);yy+=th+(l.Font.Bold?(int)(3*s):(int)(13*s));}body.AutoScrollMinSize=new Size(0,yy);close.SetBounds(Math.Max(m,ClientSize.Width-m-(int)(155*s)),ClientSize.Height-m-h,(int)(155*s),h);};Resize+=(x,y)=>layout();layout();
  }
 }
 sealed class ManualChecklist {
  public readonly int[] Status=new int[TestInfo.All.Length];public readonly string[] Notes=new string[TestInfo.All.Length];
  public int Done{get{return Status.Count(x=>x!=0);}}
  public string Label(int i){return Status[i]==1?"Подходит":Status[i]==2?"Нужна настройка":"Не проверено";}
  public string Report(){StringBuilder b=new StringBuilder();b.AppendLine("MonitorLab — ручной отчёт");b.AppendLine("Дата: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm"));b.AppendLine("Отмечено: "+Done+" из "+Status.Length);b.AppendLine("Оценки внесены пользователем вручную; измерений не выполнялось.\n");for(int i=0;i<Status.Length;i++){b.AppendLine(TestInfo.All[i].Name+": "+Label(i));if(!String.IsNullOrWhiteSpace(Notes[i]))b.AppendLine("  Заметка: "+Notes[i].Trim());}return b.ToString();}
 }
 sealed class ChecklistDialog:Form {
  static readonly int[] Order={10,0,1,2,3,9,4,13,5,12,6,7,15,8,14,11,16};
  ManualChecklist state;ListBox list;Picker status;TextBox note;Label title,desc,progress,notesLabel;RoundButton jump,save,close,reset;Palette p;float s;bool loading;int current;
  public int JumpTest=-1;
  public ChecklistDialog(Palette palette,float scale,ManualChecklist model){p=palette;s=scale;state=model;Text="MonitorLab · План ручной проверки";StartPosition=FormStartPosition.CenterParent;AutoScaleMode=AutoScaleMode.None;BackColor=p.Bg;MinimizeBox=false;MaximizeBox=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Size=new Size(Math.Min(Screen.PrimaryScreen.WorkingArea.Width-30,(int)(820*s)),Math.Min(Screen.PrimaryScreen.WorkingArea.Height-40,(int)(550*s)));MinimumSize=new Size(550,380);
   title=L("План настройки",22,true);progress=L("",13,false);desc=L("",16,true);notesLabel=L("Личная заметка (необязательно)",12,false);
   list=new ListBox{BackColor=p.Card,ForeColor=p.Text,BorderStyle=BorderStyle.None,Font=Art.Font(14*s),IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=(int)(28*s)};list.DrawItem+=(a,b)=>{if(b.Index<0)return;bool sel=(b.State&DrawItemState.Selected)!=0;using(var brush=new SolidBrush(sel?p.CardHover:p.Card))b.Graphics.FillRectangle(brush,b.Bounds);if(sel)using(var brush=new SolidBrush(p.Accent))b.Graphics.FillRectangle(brush,b.Bounds.X,b.Bounds.Y,3,b.Bounds.Height);Art.Text(b.Graphics,list.Items[b.Index].ToString(),list.Font,sel?p.Text:p.Dim,new RectangleF(b.Bounds.X+8,b.Bounds.Y,b.Bounds.Width-12,b.Bounds.Height),StringAlignment.Near,StringAlignment.Center);};Controls.Add(list);status=new Picker{P=p,S=s};status.Items.AddRange(new[]{ "Не проверено","Подходит","Нужна настройка"});Controls.Add(status);
   note=new TextBox{Multiline=true,MaxLength=1500,ScrollBars=ScrollBars.Vertical,BackColor=p.Card,ForeColor=p.Text,BorderStyle=BorderStyle.FixedSingle,Font=Art.Font(14*s)};Controls.Add(note);
   jump=B("Перейти к тесту",true);save=B("Сохранить отчёт…",false);close=B("Закрыть",false);reset=B("Сбросить отметки",false);
   list.SelectedIndexChanged+=(a,b)=>{if(!loading&&list.SelectedIndex>=0)SelectIndex(list.SelectedIndex);};status.SelectedIndexChanged+=(a,b)=>{if(!loading&&status.SelectedIndex>=0){state.Status[current]=status.SelectedIndex;RefreshList();}};note.TextChanged+=(a,b)=>{if(!loading)state.Notes[current]=note.Text;};
   jump.Click+=(a,b)=>{JumpTest=current;DialogResult=DialogResult.Retry;Close();};close.Click+=(a,b)=>Close();save.Click+=(a,b)=>{using(var dlg=new SaveFileDialog{Title="Сохранить ручной отчёт",Filter="Текстовый отчёт (*.txt)|*.txt",FileName="MonitorLab-Отчёт.txt",InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),DefaultExt="txt",AddExtension=true,OverwritePrompt=true}){if(dlg.ShowDialog(this)!=DialogResult.OK)return;try{File.WriteAllText(dlg.FileName,state.Report(),new UTF8Encoding(true));MessageBox.Show(this,"Отчёт сохранён.","MonitorLab",MessageBoxButtons.OK,MessageBoxIcon.Information);}catch(Exception ex){MessageBox.Show(this,"Не удалось сохранить: "+ex.Message,"MonitorLab",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}};
   reset.Click+=(a,b)=>{if(MessageBox.Show(this,"Сбросить все ручные отметки и заметки этой сессии?","MonitorLab",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){Array.Clear(state.Status,0,state.Status.Length);Array.Clear(state.Notes,0,state.Notes.Length);RefreshList();SelectIndex(Math.Max(0,list.SelectedIndex));}};
   RefreshList();SelectIndex(0);Resize+=(a,b)=>LayoutAll();LayoutAll();
  }
  Label L(string txt,float size,bool bold){var l=new Label{Text=txt,Font=Art.Font(size*s,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?p.Text:p.Dim,AutoSize=false};Controls.Add(l);return l;}
  RoundButton B(string t,bool primary){var b=new RoundButton(t,primary){P=p,S=s};Controls.Add(b);return b;}
  void RefreshList(){int row=Math.Max(0,Array.IndexOf(Order,current));loading=true;list.Items.Clear();foreach(int i in Order)list.Items.Add((state.Status[i]==1?"✓":state.Status[i]==2?"!":"○")+"  "+TestInfo.All[i].Name+"  ·  "+state.Label(i));list.SelectedIndex=row;loading=false;progress.Text="Отмечено "+state.Done+" из "+state.Status.Length+"  ·  только ваша ручная оценка";}
  void SelectIndex(int row){loading=true;current=Order[Math.Max(0,Math.Min(Order.Length-1,row))];list.SelectedIndex=row;desc.Text=TestInfo.All[current].Name;status.SelectedIndex=state.Status[current];note.Text=state.Notes[current]??"";loading=false;}
  void LayoutAll(){int m=(int)(18*s),g=(int)(12*s),W=ClientSize.Width,H=ClientSize.Height,top=(int)(80*s),bh=(int)(39*s);title.SetBounds(m,m,W-2*m,(int)(35*s));progress.SetBounds(m,m+(int)(38*s),W-2*m,(int)(24*s));int split=Math.Min(W/2,(int)(365*s));list.SetBounds(m,top,split-m,Math.Max(80,H-top-bh-m*2));int x=split+g,w=Math.Max(100,W-x-m);desc.SetBounds(x,top,w,(int)(29*s));status.SetBounds(x,top+(int)(36*s),w,(int)(32*s));notesLabel.SetBounds(x,top+(int)(84*s),w,(int)(22*s));note.SetBounds(x,top+(int)(108*s),w,Math.Max(40,H-top-(int)(108*s)-bh*2-m*3));jump.SetBounds(x,H-m-bh*2-g,w,bh);int y=H-m-bh;close.SetBounds(W-m-(int)(120*s),y,(int)(120*s),bh);int rw=(int)(160*s);reset.SetBounds(m,y,rw,bh);save.SetBounds(m+rw+g,y,Math.Max(80,W-m*3-rw-g-(int)(120*s)),bh);}
 }
}