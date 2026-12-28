using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

public partial class Transfer {
 public async Task Relocate(string folder,Action persist,Action<double> progress){
  if(Busy||IsTorrent||State=="Finished"||State=="Queued")throw new IOException("Pause the direct download first.");
  if(Parts!=1&&Parts!=4&&Parts!=8)throw new IOException("Unknown part layout.");
  string oldPath=PathName,oldRoot=OrganizationRoot,oldState=State,oldError=Error;
  long oldDone=Done;
  int count=Parts;
  var dest=Path.Combine(folder,Path.GetFileName(oldPath));
  if(DownloadFolders.SamePath(oldPath,dest))throw new IOException("Choose a different folder.");
  if(File.Exists(dest)||Directory.Exists(dest))throw new IOException("A file with that name already exists. Choose another folder.");
  var target=new Transfer{PathName=dest,Id=Id};
  var indices=Enumerable.Range(0,count).ToArray();
  var sources=indices.Select(Part).ToArray();
  bool moved= !sources.Any(File.Exists)&&indices.Any(i=>File.Exists(target.Part(i)));
  if(!moved&&indices.Any(i=>File.Exists(target.Part(i))))throw new IOException("Parts exist in both folders. Choose an empty destination.");
  if(moved)sources=indices.Select(target.Part).ToArray();
  var lengths=sources.Select(f=>File.Exists(f)?new FileInfo(f).Length:0L).ToArray();
  long saved=lengths.Sum();
  if(saved<Done)throw new IOException("Some saved parts are missing. Put all parts together in the original or selected folder.");
  if(Size>0&&indices.Any(i=>lengths[i]>Size/count+(i==count-1?Size%count:0)))
   throw new IOException("A part exceeds its expected size.");
  bool merge=count>1&&Size>0&&saved==Size;
  long required=Size>0?checked(Size*(count>1&&!merge?2L:1L)):saved;
  if(moved)required-=saved;
  if(moved&&merge)required=Size;
  var drive=new DriveInfo(Path.GetPathRoot(folder));
  if(drive.AvailableFreeSpace<required)throw new IOException("Choose a drive with at least "+Math.Ceiling(required/1073741824.0)+" GiB free for the download and assembly.");
  var created=new List<string>();
  if(moved&&merge)target.Id=Guid.NewGuid().ToString("N");
  // Part 8 is disposable assembly scratch. Release it before saving a queue on a full drive.
  if(count>1&&saved==Size&&File.Exists(Part(8)))File.Delete(Part(8));
  string oldId=Id;
  try{
   await Task.Run(()=>{
    long copied=0;
    var buffer=new byte[4194304];
    var verify=new byte[buffer.Length];
    foreach(int i in indices){
     if(lengths[i]==0||moved&&!merge)continue;
     string path=target.Part(merge?0:i);
     using(var input=File.OpenRead(sources[i]))
     using(var output=new FileStream(path,merge&&i>0?FileMode.Open:FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None)){
      if(!merge||i==0)created.Add(path);
      if(input.Length!=lengths[i])throw new IOException("Source changed during move.");
      output.Position=output.Length;
      int n;
      while((n=input.Read(buffer,0,buffer.Length))>0){
       output.Write(buffer,0,n);
       copied+=n;
       progress(100.0*copied/saved);
      }
      output.Flush(true);
      output.Position-=input.Length;
      input.Position=0;
      while((n=input.Read(buffer,0,buffer.Length))>0){
       int read=0;
       while(read<n){
        int chunk=output.Read(verify,read,n-read);
        if(chunk==0)throw new IOException("Incomplete copy.");
        read+=chunk;
       }
       for(int k=0;k<n;k++)if(buffer[k]!=verify[k])throw new IOException("Copy verification failed.");
      }
     }
    }
   });
   PathName=dest;OrganizationRoot=null;Id=target.Id;Done=saved;
   if(merge)Parts=1;
   State="Paused";Error="";
   persist();
  }catch{
   PathName=oldPath;OrganizationRoot=oldRoot;Parts=count;Id=oldId;State=oldState;Error=oldError;Done=oldDone;
   foreach(var path in created)try{File.Delete(path);}catch(IOException){}
   throw;
  }
  if(!moved||merge){
   foreach(var path in sources){
    try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
   }
  }
 }
}
public partial class WillDM {
 bool movingTransfer;
 void MoveTransfer(Transfer job){
  if(job==null||job.IsTorrent||job.State=="Finished"||job.Busy||job.State=="Queued"){
   MessageBox.Show("Choose a paused or failed direct download. Pause an active download before moving it.","WillDM");return;
  }
  StackPanel body;
  var dialog=Dialog("Move transfer",out body);
  body.Children.Add(T(TransferTitle(job),16,dark,true));
  body.Children.Add(Note(Format(job.Done)+" saved. Choose a folder on another drive. WillDM verifies the copy before removing the original parts."));
  var path=Folder(body,Path.GetDirectoryName(job.PathName));
  var message=Note("If you already moved all the parts manually, select their current folder.");
  body.Children.Add(message);
  var bar=new ProgressBar{Height=7,Foreground=C(accent)};
  body.Children.Add(bar);
  var cancel=B("Cancel",dialog.Close);
  var move=B("Move and resume",()=>{},true);
  Actions(body,cancel,move);
  dialog.Closing+=(s,e)=>e.Cancel=movingTransfer;
  move.Click+=async(s,e)=>{
   try{
    var destination=ValidateFolder(path.Text);
    if(jobs.Any(x=>x!=job&&DownloadFolders.SamePath(x.PathName,Path.Combine(destination,Path.GetFileName(job.PathName)))))
     throw new IOException("Another transfer uses that destination.");
    movingTransfer=true;
    move.IsEnabled=cancel.IsEnabled=path.IsEnabled=false;
    message.Text="Copying and verifying saved data…";
    var updates=new Progress<double>(value=>{bar.Value=value;message.Text="Copying and verifying  ·  "+value.ToString("0.#")+"% copied";});
    await job.Relocate(destination,SaveQueue,value=>((IProgress<double>)updates).Report(value));
    Resume(new[]{job});dirty=true;Save();RefreshRows();
    movingTransfer=false;dialog.Close();ShowTransfer(job);
   }catch(Exception ex){message.Text=ex.Message;}
   finally{movingTransfer=false;move.IsEnabled=cancel.IsEnabled=path.IsEnabled=true;}
  };
  dialog.ShowDialog();
 }
}

