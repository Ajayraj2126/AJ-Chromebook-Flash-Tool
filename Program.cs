using System.Diagnostics;
using System.Security.Cryptography;
using System.Drawing;
using System.Windows.Forms;
static class Program {
 [STAThread] static void Main(){ApplicationConfiguration.Initialize();Application.Run(new MainForm());}
}
sealed class MainForm : Form {
 readonly TextBox backend=new(), chip=new(), board=new(), image=new(), log=new();
 readonly CheckBox safe=new(){Text="I physically verified supply, logic voltage and wiring",AutoSize=true};
 readonly FlowLayoutPanel actions=new(){AutoSize=true,Dock=DockStyle.Fill};
 string? backup, backupChip, backupHash, backupBackend;
 bool busy;
 public MainForm(){
 Text="AJ Chromebook Flash Tool | Service Edition 0.2"; Size=new Size(1000,720); MinimumSize=new Size(850,650); StartPosition=FormStartPosition.CenterScreen; BackColor=Color.FromArgb(22,28,38);ForeColor=Color.White;Font=new Font("Segoe UI",11);
 var grid=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),ColumnCount=1,RowCount=10};
 for(int i=0;i<9;i++)grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));
 Controls.Add(grid);
 grid.Controls.Add(new Label{Text="AJ / CHROMEBOOK FLASH TOOL",Font=new Font("Segoe UI",22,FontStyle.Bold),AutoSize=true});
 grid.Controls.Add(new Label{Text="EXTERNAL SPI SERVICE  •  CH341A  •  DEVELOPMENT PREVIEW",AutoSize=true});
 AddField(grid,"Flashrom executable",backend,true);backend.Text=Path.Combine(AppContext.BaseDirectory,"backend","flashrom.exe");
 AddField(grid,"Board / model (manual reference)",board,false);
 AddField(grid,"Exact detected chip name (blank for probe)",chip,false);
 AddField(grid,"Firmware image",image,true);
 grid.Controls.Add(safe);grid.Controls.Add(actions);
 AddButton("USB detection",DetectUsb);
 AddButton("Compare BINs",CompareBins);
 AddButton("Probe",async()=>{InvalidateBackup();await Run();});
 AddButton("Double backup",Backup);
 AddButton("Verify image",async()=>{RequireImage();await Run("-v",image.Text);});
 AddButton("Write + verify",Write);
 AddButton("Models",()=>{Process.Start(new ProcessStartInfo("https://coolstar.org/chromebook/windows.html"){UseShellExecute=true});return Task.CompletedTask;});
 AddButton("Save log",()=>{using var d=new SaveFileDialog{Filter="Text|*.txt"};if(d.ShowDialog()==DialogResult.OK)File.WriteAllText(d.FileName,log.Text);return Task.CompletedTask;});
 grid.Controls.Add(new Label{Text="Operation log",AutoSize=true});
 log.Multiline=true;log.ReadOnly=true;log.Dock=DockStyle.Fill;log.ScrollBars=ScrollBars.Both;log.WordWrap=false;log.BackColor=Color.FromArgb(10,15,22);log.ForeColor=Color.LightGreen;grid.Controls.Add(log);
 FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
 Log("Ready. Disconnect AC and battery before attaching programmer.");
 }
 async Task DetectUsb(){
 var psi=new ProcessStartInfo("powershell.exe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
 foreach(var a in new[]{"-NoProfile","-NonInteractive","-Command","Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -match 'VID_(1A86|4348)&PID_5512' } | Format-List Status,FriendlyName,InstanceId | Out-String"})psi.ArgumentList.Add(a);
 using var p=Process.Start(psi)!;var output=p.StandardOutput.ReadToEndAsync();var err=p.StandardError.ReadToEndAsync();await p.WaitForExitAsync();var result=await output;Log(await err);if(p.ExitCode!=0)throw new Exception("USB enumeration failed.");Log(string.IsNullOrWhiteSpace(result)?"No matching CH341A parallel-mode USB ID found.":result);
 }
 Task CompareBins(){using var d=new OpenFileDialog{Title="Select two firmware files",Multiselect=true};if(d.ShowDialog()!=DialogResult.OK)return Task.CompletedTask;if(d.FileNames.Length!=2)throw new Exception("Select exactly two files.");foreach(var p in d.FileNames)Log($"{p}: {new FileInfo(p).Length} bytes SHA256 {Hash(p)}");Log(Hash(d.FileNames[0])==Hash(d.FileNames[1])?"Files match.":"Files differ.");return Task.CompletedTask;}
 void AddField(TableLayoutPanel grid,string name,TextBox box,bool browse){
 var row=new TableLayoutPanel{ColumnCount=3,AutoSize=true,Dock=DockStyle.Top};
 row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,290));row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,90));
 row.Controls.Add(new Label{Text=name,AutoSize=true,Anchor=AnchorStyles.Left});box.Dock=DockStyle.Fill;row.Controls.Add(box);
 if(browse){var b=new Button{Text="Browse",AutoSize=true};b.Click+=(s,e)=>{using var d=new OpenFileDialog();if(d.ShowDialog()==DialogResult.OK)box.Text=d.FileName;};row.Controls.Add(b);}grid.Controls.Add(row);
 }
 void AddButton(string name,Func<Task> work){var b=new Button{Text=name,AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(42,64,91)};actions.Controls.Add(b);b.Click+=async(s,e)=>{if(busy)return;busy=true;foreach(Control c in Controls)c.Enabled=false;try{await work();}catch(Exception ex){Log("ERROR: "+ex.Message);MessageBox.Show(ex.Message,"AJ Flash Tool");}finally{foreach(Control c in Controls)c.Enabled=true;busy=false;}};}
 void Log(string text)=>log.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}"+Environment.NewLine);
 void InvalidateBackup(){backup=null;backupChip=null;backupHash=null;backupBackend=null;}
 static string Hash(string p){using var s=File.OpenRead(p);return Convert.ToHexString(SHA256.HashData(s));}
 void RequireImage(){if(!File.Exists(image.Text))throw new Exception("Select a firmware image.");}
 async Task Run(params string[] args){
 if(!safe.Checked)throw new Exception("Verify voltage and wiring first.");
 if(!File.Exists(backend.Text))throw new Exception("Select a trusted flashrom executable.");
 var psi=new ProcessStartInfo(Path.GetFullPath(backend.Text)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
 psi.ArgumentList.Add("-p");psi.ArgumentList.Add("ch341a_spi");
 if(!string.IsNullOrWhiteSpace(chip.Text)){psi.ArgumentList.Add("-c");psi.ArgumentList.Add(chip.Text.Trim());}
 foreach(var a in args)psi.ArgumentList.Add(a);
 Log("flashrom "+string.Join(" ",psi.ArgumentList));
 using var p=Process.Start(psi)??throw new Exception("Cannot start backend.");
 var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();await p.WaitForExitAsync();Log(await stdout);Log(await stderr);
 if(p.ExitCode!=0)throw new Exception("flashrom exit code "+p.ExitCode);
 }
 async Task Backup(){
 InvalidateBackup();if(string.IsNullOrWhiteSpace(chip.Text))throw new Exception("Enter exact detected chip name.");
 var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"AJ-Flash-Backups",Guid.NewGuid().ToString());Directory.CreateDirectory(dir);
 var a=Path.Combine(dir,"original.bin");var b=Path.Combine(dir,"second.bin");await Run("-r",a);await Run("-r",b);
 var h=Hash(a);if(h!=Hash(b))throw new Exception("Reads differ.");
 var bytes=File.ReadAllBytes(a);if(bytes.Length==0||bytes.All(x=>x==0)||bytes.All(x=>x==255))throw new Exception("Blank backup.");
 backup=a;backupChip=chip.Text.Trim();backupHash=h;backupBackend=Hash(backend.Text);Log("Verified backup: "+a+" SHA256 "+h);
 }
 async Task Write(){
 RequireImage();if(backup==null||backupChip!=chip.Text.Trim()||backupHash!=Hash(backup)||backupBackend!=Hash(backend.Text))throw new Exception("Perform a fresh double backup.");
 if(string.IsNullOrWhiteSpace(board.Text))throw new Exception("Enter board reference.");
 if(new FileInfo(image.Text).Length!=new FileInfo(backup).Length)throw new Exception("Image size mismatch.");
 if(MessageBox.Show("Confirm exact board image and preservation of required device data. Writing can brick the device. Continue?","Confirm write",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
 var staged=Path.Combine(Path.GetDirectoryName(backup)!,"target-"+Guid.NewGuid()+".bin");File.Copy(image.Text,staged);
 var pre=Path.Combine(Path.GetDirectoryName(backup)!,"prewrite-"+Guid.NewGuid()+".bin");await Run("-r",pre);if(Hash(pre)!=backupHash){InvalidateBackup();throw new Exception("Current chip differs from backup.");}
 InvalidateBackup();await Run("-w",staged);await Run("-v",staged);Log("Write and verification completed.");
 }
}