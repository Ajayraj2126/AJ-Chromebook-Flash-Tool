using System.Drawing;
using System.Windows.Forms;
partial class MainForm {
 void InstallProfessionalShell(TabControl tabs){
 var bg=Color.FromArgb(16,23,34);var surface=Color.FromArgb(29,41,57);var fg=Color.FromArgb(226,232,240);var accent=Color.FromArgb(37,92,159);
 Controls.Remove(tabs);
 var shell=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=3,BackColor=bg};
 shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,210));shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
 shell.RowStyles.Add(new RowStyle(SizeType.Absolute,78));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,32));Controls.Add(shell);
 var header=new Label{Text="AJ  |  CHROMEBOOK FLASH TOOL\r\nProfessional Service Edition • Preview",Dock=DockStyle.Fill,Font=new Font("Segoe UI",15,FontStyle.Bold),ForeColor=fg,Padding=new Padding(18,10,0,0)};shell.Controls.Add(header,0,0);shell.SetColumnSpan(header,2);
 var nav=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=surface,Padding=new Padding(10)};shell.Controls.Add(nav,0,1);
 tabs.Appearance=TabAppearance.FlatButtons;tabs.ItemSize=new Size(1,1);tabs.SizeMode=TabSizeMode.Fixed;tabs.Dock=DockStyle.Fill;shell.Controls.Add(tabs,1,1);
 var dashboard=new TabPage("Dashboard");tabs.TabPages.Insert(0,dashboard);
 var cards=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(22)};dashboard.Controls.Add(cards);
 var heading=new Label{Text="Service dashboard",Font=new Font("Segoe UI",22,FontStyle.Bold),AutoSize=true};cards.Controls.Add(heading);
 foreach(var line in new[]{"PROGRAMMER  |  CH341A SPI","CONNECTION  |  Run USB detection to confirm","FIRMWARE  |  Select a verified board-specific image","SAFETY  |  Double backup before destructive operations","DEPENDENCIES  |  Flashrom, cbfstool and gbb_utility","VALIDATION  |  Hardware testing pending"})cards.Controls.Add(new Label{Text=line,AutoSize=false,Width=650,Height=48,Padding=new Padding(12),Margin=new Padding(0,5,0,5),BackColor=surface,ForeColor=fg});
 var footer=new Label{Text="  Windows x64  |  Service preview  |  Verify physical voltage before connecting",Dock=DockStyle.Fill,ForeColor=fg,TextAlign=ContentAlignment.MiddleLeft};shell.Controls.Add(footer,0,2);shell.SetColumnSpan(footer,2);
 var navButtons=new List<Button>();foreach(TabPage page in tabs.TabPages){var b=new Button{Text=page.Text,Width=180,Height=45,TextAlign=ContentAlignment.MiddleLeft,FlatStyle=FlatStyle.Flat,ForeColor=fg,BackColor=surface,Padding=new Padding(9,0,0,0)};b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>{if(!busy)tabs.SelectedTab=page;};nav.Controls.Add(b);navButtons.Add(b);}
 void Highlight(){for(int i=0;i<navButtons.Count;i++)navButtons[i].BackColor=i==tabs.SelectedIndex?accent:surface;}
 tabs.SelectedIndexChanged+=(_,_)=>Highlight();
 void Theme(Control c){c.ForeColor=fg;if(c is TextBox){c.BackColor=bg;}else if(c is Button b){b.BackColor=surface;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Color.FromArgb(65,80,100);}else if(c is ComboBox){c.BackColor=surface;}else if(c is TabPage||c is Panel||c is Label||c is CheckBox||c is TabControl){c.BackColor=bg;}foreach(Control child in c.Controls)Theme(child);}
 Theme(tabs);void ResizeCards(){foreach(Control c in cards.Controls)if(c!=heading)c.Width=Math.Max(120,cards.ClientSize.Width-cards.Padding.Horizontal-24);}cards.SizeChanged+=(_,_)=>ResizeCards();ResizeCards();tabs.SelectedIndex=0;Highlight();
 }
}
