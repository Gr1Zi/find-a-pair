using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FindPairGame");
        Application.Run(new Game(data));
    }
}

internal sealed class Game : Form
{
    readonly string data;
    readonly Random random = new Random();
    readonly Stopwatch clock = new Stopwatch();
    readonly Timer tick = new Timer { Interval = 80 };
    readonly Timer hide = new Timer { Interval = 850 };

    static readonly string[] Names = { "Символы", "Игральные", "Коты" };
    readonly Button[] tabs = new Button[Names.Length];
    Theme selected, preview;
    Card first, second;
    Panel sample;
    Label time, status;
    Button restart;
    long best;
    int pairs;

    internal Game(string folder)
    {
        data=folder;
        best=ReadNumber("record.txt");
        long theme=ReadNumber("theme.txt");
        if (theme >= 0 && theme < Names.Length) selected=(Theme)theme;
        Text="Найди пару";
        Font=new Font("Segoe UI",11);
        ForeColor=Art.Paper;
        BackColor=Art.Ink;
        ClientSize=new Size(480,568);
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;
        tick.Tick += delegate { UpdateTime(); };
        hide.Tick += delegate {
            hide.Stop();
            first.Display(false,false);
            second.Display(false,false);
            first=second=null;
        };
        MenuScreen();
    }

    long ReadNumber(string file)
    {
        long number;
        try {
            return long.TryParse(File.ReadAllText(Path.Combine(data,file)),out number) ? number : 0;
        }
        catch (IOException) { return 0; }
        catch (UnauthorizedAccessException) { return 0; }
    }

    bool SaveNumber(string file, long number)
    {
        try {
            Directory.CreateDirectory(data);
            File.WriteAllText(Path.Combine(data,file),number.ToString(CultureInfo.InvariantCulture));
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    static string Seconds(long ms) { return (ms/1000.0).ToString("0.0", CultureInfo.GetCultureInfo("ru-RU"))+" с"; }
    string RecordText() { return "Рекорд   " + (best>0 ? Seconds(best) : "—"); }

    void ClearScreen()
    {
        tick.Stop(); hide.Stop(); clock.Reset();
        first=second=null;
        while (Controls.Count>0) Controls[0].Dispose();
    }

    Label Caption(string text, int x, int y, int w, int h, int size)
    {
        var label=new Label { Text=text, AutoSize=false, Font=new Font("Segoe UI",size),
            TextAlign=ContentAlignment.MiddleLeft, Bounds=new Rectangle(x,y,w,h) };
        Controls.Add(label);
        return label;
    }

    Button ActionButton(string text, int x,int y,int w,int h, Action action,bool primary)
    {
        var button=new Button { Text=text, Bounds=new Rectangle(x,y,w,h), FlatStyle=FlatStyle.Flat,
            Cursor=Cursors.Hand, BackColor=primary ? Art.Gold : BackColor, ForeColor=primary ? Art.Ink : Art.Paper };
        button.FlatAppearance.BorderColor=primary ? Art.Gold : Color.FromArgb(112,148,131);
        button.Click += delegate { action(); };
        Controls.Add(button);
        return button;
    }

    void MenuScreen()
    {
        ClearScreen();
        var cover=new Panel { Bounds=new Rectangle(75,36,330,190) };
        cover.Paint += delegate(object sender, PaintEventArgs e) {
            for (int i=0;i<3;i++) {
                var state=e.Graphics.Save();
                e.Graphics.TranslateTransform(80+84*i,97+(i==1 ? -9 : 2));
                e.Graphics.RotateTransform((i-1)*13);
                Art.Draw(e.Graphics,new Rectangle(-52,-68,104,136),selected,new[]{3,0,2}[i],i==0,false);
                e.Graphics.Restore(state);
            }
        };
        Controls.Add(cover);
        var title=Caption("Найди пару",40,226,400,75,38);
        title.TextAlign=ContentAlignment.MiddleCenter;
        var record=Caption(RecordText(),120,300,248,36,13);
        record.ForeColor=Art.Gold; record.TextAlign=ContentAlignment.MiddleRight;
        ActionButton("Начать игру",76,382,328,54,StartGame,true);
        ActionButton("Карточки",76,450,328,54,OpenThemes,false);
    }

    void OpenThemes()
    {
        ClearScreen(); preview=selected;
        Caption("Карточки",32,18,350,54,26);
        for (int i=0;i<Names.Length;i++) {
            Theme theme=(Theme)i;
            tabs[i]=ActionButton(Names[i],32+140*i,88,134,44,delegate { PreviewTheme(theme); },false);
        }
        sample=new Panel { Bounds=new Rectangle(32,162,416,242) };
        sample.Paint += delegate(object sender,PaintEventArgs e) {
            for(int i=0;i<8;i++)
                Art.Draw(e.Graphics,new Rectangle((i%4)*105,6+(i/4)*118,98,108),preview,i,false,false);
        };
        Controls.Add(sample);
        ActionButton("Выбор",32,435,416,52,delegate {
            selected=preview;
            if (!SaveNumber("theme.txt",(int)selected)) MessageBox.Show(this,"Выбор действует до закрытия игры.");
            MenuScreen();
        },true);
        ActionButton("Назад",32,499,416,42,MenuScreen,false);
        PreviewTheme(selected);
    }

    void PreviewTheme(Theme theme)
    {
        preview=theme;
        for(int i=0;i<tabs.Length;i++) {
            tabs[i].BackColor=i==(int)theme ? Art.Paper : BackColor;
            tabs[i].ForeColor=i==(int)theme ? Art.Ink : Art.Paper;
        }
        sample.Invalidate();
    }

    void StartGame()
    {
        ClearScreen(); pairs=0;
        Caption("Найди пару",32,13,284,52,26);
        ActionButton("В меню",345,24,103,35,MenuScreen,false);
        time=Caption("",32,75,187,32,13);
        var record=Caption(RecordText(),220,75,228,32,13);
        record.TextAlign=ContentAlignment.MiddleRight; record.ForeColor=Art.Gold;
        status=Caption("Откройте две карточки.",32,109,420,30,11);
        var deck=new int[16];
        for(int i=0;i<deck.Length;i++) deck[i]=i/2;
        for(int i=deck.Length-1;i>0;i--) {
            int j=random.Next(i+1);
            int value=deck[i]; deck[i]=deck[j]; deck[j]=value;
        }
        for(int i=0;i<deck.Length;i++) {
            var card=new Card(selected,deck[i]) { Bounds=new Rectangle(32+105*(i%4),150+84*(i/4),99,78) };
            card.Click += delegate { Flip(card,record); };
            Controls.Add(card);

        }
        restart=ActionButton("Начать заново",32,502,414,46,StartGame,true);
        clock.Restart(); UpdateTime(); tick.Start();
    }

    void UpdateTime() { time.Text="Время   "+Seconds(clock.ElapsedMilliseconds); }

    void Flip(Card card, Label record)
    {
        if(!clock.IsRunning || hide.Enabled || card.Revealed) return;
        card.Display(true,false);
        if(first==null) { first=card; return; }
        if(first.Face!=card.Face) { second=card; hide.Start(); return; }
        first.Display(true,true); card.Display(true,true);
        first=null;
        pairs++;
        status.Text="Найдено пар: "+pairs+" из 8";
        if(pairs!=8) return;
        clock.Stop(); tick.Stop(); UpdateTime();
        status.Text="Все пары найдены!";
        long elapsed=clock.ElapsedMilliseconds;
        if(best<=0 || elapsed<best) {
            best=elapsed;
            record.Text=RecordText();
            status.Text=SaveNumber("record.txt",best) ? "Все пары найдены! Новый рекорд." : "Победа! Сохранить рекорд не удалось.";
        }
        restart.Text="Сыграть ещё";
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing) { tick.Dispose(); hide.Dispose(); }
        base.Dispose(disposing);
    }
}

