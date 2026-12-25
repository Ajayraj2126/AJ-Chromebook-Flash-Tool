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
 var buttons=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Width=760};panel.Controls.Add(buttons);panel.Controls.Add(status);
 void Add(string name,Func<Task> action){var b=new Button{Text=name,AutoSize=true,MinimumSize=new Size(150,36),Margin=new Padding(4)};buttons.Controls.Add(b);b.Click+=async(_,_)=>{if(busy)return;busy=true;tabs.Enabled=false;try{await action();status.AppendText("Completed.\r\n");}catch(Exception e){status.AppendText(e.Message+"\r\n");Log(e.Message);}finally{tabs.Enabled=true;busy=false;}};}
 async Task<string> Utility(string exe,string linux,params string[] args){if(!useWsl.Checked)return await Capture(exe,args);var prefix=new List<string>();if(!string.IsNullOrWhiteSpace(distro.Text))prefix.AddRange(new[]{"--distribution",distro.Text.Trim()});prefix.Add("--exec");var converted=new List<string>();foreach(var arg in args){if(Path.IsPathFullyQualified(arg)){var pathArgs=new List<string>(prefix){"wslpath","-a",arg};converted.Add((await Capture("wsl.exe",pathArgs.ToArray())).Trim());}else converted.Add(arg);}var command=new List<string>(prefix){linux};command.AddRange(converted);return await Capture("wsl.exe",command.ToArray());}
 Add("Check WSL tools",async()=>{if(!useWsl.Checked)throw new Exception("Enable WSL mode first.");var p=new List<string>();if(!string.IsNullOrWhiteSpace(distro.Text))p.AddRange(new[]{"--distribution",distro.Text.Trim()});p.AddRange(new[]{"--exec","which","cbfstool","gbb_utility"});status.AppendText(await Capture("wsl.exe",p.ToArray()));});
 Add("Install WSL / Ubuntu",async()=>{if(!Confirm("Install WSL and Ubuntu using Windows setup? Administrator approval and restart may be required."))return;await Run("wsl.exe",new[]{"--install","-d","Ubuntu","--no-launch"});status.AppendText("Restart Windows if requested, initialize Ubuntu, then provision tools.\r\n");});
 Add("Provision Ubuntu tools",async()=>{if(!Confirm("Install firmware utilities in the selected Ubuntu distribution?"))return;var p=new List<string>();if(!string.IsNullOrWhiteSpace(distro.Text))p.AddRange(new[]{"--distribution",distro.Text.Trim()});p.AddRange(new[]{"--user","root","--exec","bash","-lc","apt-get update && apt-get install -y coreboot-utils vboot-utils curl git ca-certificates && command -v cbfstool && command -v gbb_utility"});await Run("wsl.exe",p.ToArray());useWsl.Checked=true;});
 var version=Field("UEFI release (blank = latest)","");
 Add("Download official UEFI ROM",async()=>{
 if(!useWsl.Checked)throw new Exception("Enable WSL mode and provision tools first.");
 string token=board.Text.Trim();if(!Regex.IsMatch(token,@"^[A-Za-z0-9][A-Za-z0-9 _-]{0,127}$"))throw new Exception("Enter a board or HWID.");
 string ver=version.Text.Trim();if(ver.Length>0&&!Regex.IsMatch(ver,@"^[0-9]+\.[0-9]+$"))throw new Exception("Invalid release version.");
 if(!Confirm("Download official firmware for "+token+"? Confirm board before flashing."))return;
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"AJ-Firmware",Guid.NewGuid().ToString());Directory.CreateDirectory(dir);
 var p=new List<string>();if(!string.IsNullOrWhiteSpace(distro.Text))p.AddRange(new[]{"--distribution",distro.Text.Trim()});p.Add("--exec");
 var convert=new List<string>(p){"wslpath","-a",dir};string linuxDir=(await Capture("wsl.exe",convert.ToArray())).Trim();
 var cmd=new List<string>(p){"bash","-c","set -eu; d=$(mktemp -d); trap 'rm -rf \"$d\"' EXIT; git clone --depth 1 https://github.com/MrChromebox/scripts.git \"$d/scripts\"; bash \"$d/scripts/download-fullrom.sh\" \"$@\"", "aj-download","-o",linuxDir};if(ver.Length>0)cmd.Add(ver);cmd.Add(token);await Run("wsl.exe",cmd.ToArray());
 var files=Directory.GetFiles(dir,"*.rom",SearchOption.AllDirectories);if(files.Length!=1)throw new Exception("Expected exactly one downloaded ROM.");
 long size=new FileInfo(files[0]).Length;if(size!=8388608&&size!=16777216&&size!=33554432)throw new Exception("Unexpected ROM size.");
 image.Text=files[0];status.AppendText("Downloaded (confirm board and upstream integrity before writing): "+files[0]+"\\r\\nSHA256: "+Hash(files[0])+"\\r\\n");
 });
 Add("WP status",async()=>{await Flash("--wp-status");status.AppendText("See Programmer log for status.\r\n");});
 Add("First-time UEFI: clear software WP",async()=>{
 if(mode.SelectedIndex!=0)throw new Exception("Select UEFI Full ROM mode.");
 RequireImage();
 if(string.IsNullOrWhiteSpace(chip.Text)||!safe.Checked||!confirm.Checked)throw new Exception("Confirm exact AP chip, voltage, wiring, board and same-device origin.");
 if(chip.Text.Contains("W25X40",StringComparison.OrdinalIgnoreCase))throw new Exception("EC chip blocked.");
 await Prewrite();
 if(!Confirm("Only for first-time UEFI Full ROM installation on original stock firmware. Confirm this is your authorized device, not previously converted, and you have a verified backup. Disable software write protection and clear its protected range?"))return;
 await Flash("--wp-status");
 await Flash("--wp-disable");
 await Flash("--wp-range","0,0");
 var wpArgs=new List<string>{"-p","ch341a_spi","-c",chip.Text.Trim(),"--wp-status"};
 string finalStatus=await Capture(engine.Text,wpArgs.ToArray());
 Log(finalStatus);
 if(!WpCleared(finalStatus))throw new Exception("WP verification failed or unsupported status format. Stop and inspect the programmer log before flashing.");
 status.AppendText("Verified: software WP disabled and protected range zero.\r\n");
 });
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
 void FitRecovery(){int width=Math.Max(180,panel.ClientSize.Width-panel.Padding.Horizontal-30);foreach(Control c in panel.Controls){if(c is TextBox || c is FlowLayoutPanel)c.Width=width;else if(c is CheckBox || c is Label)c.MaximumSize=new Size(width,0);else if(c is ComboBox)c.Width=Math.Min(440,width);}buttons.MaximumSize=new Size(width,0);status.Height=Math.Max(180,panel.ClientSize.Height/3);}
 panel.SizeChanged+=(_,_)=>FitRecovery();FitRecovery();
 }
 static bool WpCleared(string output){
 var modes=Regex.Matches(output,@"(?im)^\s*(?:WP|write protection)\s*(?:mode|status)?\s*:\s*(disabled|enabled|hardware|power cycle|permanent)\s*\r?$");
 var ranges=Regex.Matches(output,@"(?im)^\s*(?:WP|write protection|protected)\s+range\s*:\s*(?:start\s*=\s*)?(0x[0-9a-f]+|\d+)\s*,\s*(?:len(?:gth)?\s*=\s*)?(0x[0-9a-f]+|\d+)\s*\r?$");
 return modes.Count==1 && modes[0].Groups[1].Value.Equals("disabled",StringComparison.OrdinalIgnoreCase) && ranges.Count==1 && Regex.IsMatch(ranges[0].Groups[1].Value,@"^(?:0x)?0+$",RegexOptions.IgnoreCase) && Regex.IsMatch(ranges[0].Groups[2].Value,@"^(?:0x)?0+$",RegexOptions.IgnoreCase);
 }
 async Task<string> Capture(string exe,string[] args){var p=new ProcessStartInfo(exe){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};foreach(var a in args)p.ArgumentList.Add(a);using var proc=Process.Start(p)??throw new Exception("Cannot start utility");var o=proc.StandardOutput.ReadToEndAsync();var e=proc.StandardError.ReadToEndAsync();await proc.WaitForExitAsync();var output=await o;var err=await e;if(proc.ExitCode!=0)throw new Exception(err);return output;}
}
