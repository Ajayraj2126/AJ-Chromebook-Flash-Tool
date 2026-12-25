using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows.Forms;
partial class MainForm {
 void AddServiceTab(TabControl tabs){
 var page=new TabPage("Recovery & identity");tabs.TabPages.Add(page);
 var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(16)};page.Controls.Add(panel);
 var status=new TextBox{Multiline=true,ReadOnly=true,Width=760,Height=180,ScrollBars=ScrollBars.Both};
 TextBox Field(string label,string initial){panel.Controls.Add(new Label{Text=label,AutoSize=true});var t=new TextBox{Text=initial,Width=760};panel.Controls.Add(t);return t;}
 var cbfs=Field("Trusted Windows cbfstool executable",Path.Combine(AppContext.BaseDirectory,"backend","cbfstool.exe"));
 var gbb=Field("Trusted Windows gbb_utility executable",Path.Combine(AppContext.BaseDirectory,"backend","gbb_utility.exe"));
 var useWsl=new CheckBox{Text="Use WSL firmware utilities (installed Linux distribution)",AutoSize=true};panel.Controls.Add(useWsl);
 var distro=Field("WSL distribution (blank = default)","");
 var source=Field("Original same-device stock backup (blank = current verified backup)","");
 var mode=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=400};mode.Items.AddRange(new object[]{"UEFI Full ROM","Stock shellball","Original stock backup"});mode.SelectedIndex=0;panel.Controls.Add(mode);
 var confirm=new CheckBox{Text="I verified the original backup belongs to this exact device and target ROM matches its board.",AutoSize=true};panel.Controls.Add(confirm);
 var buttons=new FlowLayoutPanel{AutoSize=true,Width=760};panel.Controls.Add(buttons);panel.Controls.Add(status);
 void Add(string name,Func<Task> action){var b=new Button{Text=name,AutoSize=true};buttons.Controls.Add(b);b.Click+=async(_,_)=>{if(busy)return;busy=true;tabs.Enabled=false;try{await action();status.AppendText("Completed.\r\n");}catch(Exception e){status.AppendText(e.Message+"\r\n");Log(e.Message);}finally{tabs.Enabled=true;busy=false;}};}
 async Task<string> Utility(string exe,string linux,params string[] args){if(!useWsl.Checked)return await Capture(exe,args);var prefix=new List<string>();if(!string.IsNullOrWhiteSpace(distro.Text))prefix.AddRange(new[]{"--distribution",distro.Text.Trim()});prefix.Add("--exec");var converted=new List<string>();foreach(var arg in args){if(Path.IsPathFullyQualified(arg)){var pathArgs=new List<string>(prefix){"wslpath","-a",arg};converted.Add((await Capture("wsl.exe",pathArgs.ToArray())).Trim());}else converted.Add(arg);}var command=new List<string>(prefix){linux};command.AddRange(converted);return await Capture("wsl.exe",command.ToArray());}
 Add("Check WSL tools",async()=>{if(!useWsl.Checked)throw new Exception("Enable WSL mode first.");var p=new List<string>();if(!string.IsNullOrWhiteSpace(distro.Text))p.AddRange(new[]{"--distribution",distro.Text.Trim()});p.AddRange(new[]{"--exec","which","cbfstool","gbb_utility"});status.AppendText(await Capture("wsl.exe",p.ToArray()));});
 Add("WP status",async()=>{await Flash("--wp-status");status.AppendText("See Programmer log for status.\r\n");});
 Add("Official ROM downloader",()=>{Open("https://github.com/MrChromebox/scripts/blob/main/download-fullrom.sh");return Task.CompletedTask;});
 Add("Prepare identity-preserved ROM",async()=>{
 RequireImage();if(!confirm.Checked||string.IsNullOrWhiteSpace(board.Text))throw new Exception("Confirm same-device origin and board.");
 if(mode.SelectedIndex==2){status.AppendText("Original stock backup selected: no identity injection.\r\n");return;}
 string original=string.IsNullOrWhiteSpace(source.Text)?backup??"":source.Text;
 if(File.Exists(original))original=Path.GetFullPath(original);
 if(!File.Exists(original)||(!useWsl.Checked&&(!File.Exists(cbfs.Text)||!File.Exists(gbb.Text))))throw new Exception("Supply original backup and trusted native utilities.");
 if(new FileInfo(original).Length!=new FileInfo(image.Text).Length)throw new Exception("ROM size mismatch.");
 using var save=new SaveFileDialog{Filter="ROM|*.rom",FileName="prepared.rom"};if(save.ShowDialog()!=DialogResult.OK)return;
 string target=Path.GetFullPath(save.FileName);if(File.Exists(target))throw new Exception("Choose a new output filename.");
 string dir=Path.Combine(Path.GetTempPath(),"AJ-"+Guid.NewGuid());Directory.CreateDirectory(dir);
 try{string vpd=Path.Combine(dir,"vpd.bin"),hw=Path.Combine(dir,"hwid.txt"),work=Path.Combine(dir,"work.rom"),check=Path.Combine(dir,"check.bin");File.Copy(image.Text,work);
 await Utility(cbfs.Text,"cbfstool",new[]{original,"read","-r","RO_VPD","-f",vpd});
 if(!File.Exists(vpd)||new FileInfo(vpd).Length==0)throw new Exception("VPD extraction failed.");
 string raw=await Utility(gbb.Text,"gbb_utility",new[]{original,"--get","--hwid"});
 var match=Regex.Match(raw,@"(?m)^hardware_id:\s*([^\r\n]+)");if(!match.Success)throw new Exception("HWID not found.");
 string id=match.Groups[1].Value.Trim();if(id.Length==0)throw new Exception("Empty HWID.");File.WriteAllText(hw,id,new System.Text.UTF8Encoding(false));
 await Utility(cbfs.Text,"cbfstool",new[]{work,"write","-r","RO_VPD","-f",vpd});
 if(mode.SelectedIndex==0){await Utility(cbfs.Text,"cbfstool",new[]{work,"add","-n","hwid","-f",hw,"-t","raw"});string verify=Path.Combine(dir,"hwcheck");await Utility(cbfs.Text,"cbfstool",new[]{work,"extract","-n","hwid","-f",verify});if(Hash(hw)!=Hash(verify))throw new Exception("HWID verification failed.");}
 else{await Utility(gbb.Text,"gbb_utility",new[]{work,"--set","--hwid="+id});string result=await Utility(gbb.Text,"gbb_utility",new[]{work,"--get","--hwid"});var m=Regex.Match(result,@"(?m)^hardware_id:\s*([^\r\n]+)");if(!m.Success||m.Groups[1].Value.Trim()!=id)throw new Exception("HWID verification failed.");}
 await Utility(cbfs.Text,"cbfstool",new[]{work,"read","-r","RO_VPD","-f",check});if(Hash(vpd)!=Hash(check))throw new Exception("VPD verification failed.");
 if(new FileInfo(work).Length!=new FileInfo(original).Length)throw new Exception("Prepared ROM size changed.");
 File.Copy(work,target);status.AppendText("Prepared copy: "+target+"\r\nSHA256: "+Hash(target)+"\r\n");image.Text=target;
 }finally{Directory.Delete(dir,true);}
 });
 }
 async Task<string> Capture(string exe,string[] args){var p=new ProcessStartInfo(exe){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};foreach(var a in args)p.ArgumentList.Add(a);using var proc=Process.Start(p)??throw new Exception("Cannot start utility");var o=proc.StandardOutput.ReadToEndAsync();var e=proc.StandardError.ReadToEndAsync();await proc.WaitForExitAsync();var output=await o;var err=await e;if(proc.ExitCode!=0)throw new Exception(err);return output;}
}
