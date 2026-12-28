using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class AtualizarIcones {
  static Bitmap LoadSource(string path) {
    byte[] data=File.ReadAllBytes(path);
    if (data.Length < 6 || BitConverter.ToUInt16(data,0)!=0 || BitConverter.ToUInt16(data,2)!=1)
      throw new Exception("O arquivo icon.ico nao e um icone ICO valido.");
    int count=BitConverter.ToUInt16(data,4), best=-1, bestSize=0, length=0;
    if (count==0 || 6+16*count>data.Length) throw new Exception("Arquivo ICO incompleto.");
    for (int i=0;i<count;i++) {
      int p=6+16*i, width=data[p]==0?256:data[p], height=data[p+1]==0?256:data[p+1];
      uint size=BitConverter.ToUInt32(data,p+8), offset=BitConverter.ToUInt32(data,p+12);
      if (size<8 || offset>(uint)data.Length || size>(uint)data.Length-offset) continue;
      int o=(int)offset;
      if (data[o]==137 && data[o+1]==80 && data[o+2]==78 && data[o+3]==71 && width*height>bestSize) {
        best=o; length=(int)size; bestSize=width*height;
      }
    }
    if (best>=0) {
      using (MemoryStream stream=new MemoryStream(data,best,length,false))
      using (Bitmap decoded=new Bitmap(stream)) return new Bitmap(decoded);
    }
    using (Icon icon=new Icon(path)) return icon.ToBitmap();
  }

  [STAThread]
  static void Main(string[] args) {
    string stage="Leitura da imagem";
    bool check = args.Length > 0 && args[0] == "--check";
    try {
      string root = AppDomain.CurrentDomain.BaseDirectory;
      using (Bitmap source = LoadSource(Path.Combine(root,"icon.ico"))) {
        stage="Geracao dos PNGs";
        string[] names = {"icon-192.png","icon-512.png","icon-512-maskable.png","apple-touch-icon.png"};
        int[] sizes = {192,512,512,180};
        for (int i=0;i<names.Length;i++) {
          int size=sizes[i], margin=i==2 ? (int)Math.Round(size*.15) : 0;
          using (Bitmap image=new Bitmap(size,size))
          using (Graphics g=Graphics.FromImage(image)) {
            g.Clear(i>=2 ? Color.FromArgb(255,255,248,237) : Color.Transparent);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.DrawImage(source,margin,margin,size-2*margin,size-2*margin);
            using (MemoryStream buffer=new MemoryStream()) {
              image.Save(buffer,ImageFormat.Png);
              if (!check) File.WriteAllBytes(Path.Combine(root,names[i]),buffer.ToArray());
            }
          }
        }
      }
      if (check) { Environment.ExitCode=0; return; }
      stage="Atualizacao da versao";
      string workerPath=Path.Combine(root,"service-worker.js");
      string worker=File.ReadAllText(workerPath);
      Match match=Regex.Match(worker,@"sabor-nordeste-pizzaria-v(\d+)");
      if (!match.Success) throw new Exception("Versao do aplicativo nao encontrada.");
      int oldVersion=int.Parse(match.Groups[1].Value), next=oldVersion+1;
      foreach (string name in new string[]{"index.html","service-worker.js"}) {
        string path=Path.Combine(root,name);
        string content=File.ReadAllText(path).Replace("v="+oldVersion,"v="+next).Replace("v"+oldVersion,"v"+next);
        File.WriteAllText(path,content,new UTF8Encoding(false));
      }
      MessageBox.Show("Icones atualizados. Publique os arquivos do projeto.","Atualizar icones");
    } catch (Exception e) {
      if (check) { Environment.ExitCode=1; return; }
      MessageBox.Show("Nao foi possivel concluir ("+stage+"): "+e.Message,"Atualizar icones");
    }
  }
}
