using System;
using System.IO;

namespace core.audiamus.util {
  public interface IFileCopyCallout {
    void ProcessBuffer (byte[] buffer, int size, long globalOffset);
  }

  public static class FileEx {

    private const int BUFSIZ = 10 * 1000 * 1000; // 10 MB
    private const int IVL_MS = 50;


    public static bool Copy (string sourceFileName, string destFileName, bool overwrite,
        Action<ProgressMessage> report = null, Func<bool> cancel = null) =>
     Copy (sourceFileName, destFileName, overwrite, null, report, cancel);

    public static bool Copy (string sourceFileName, string destFileName, bool overwrite, IFileCopyCallout callout,
      Action<ProgressMessage> report = null, Func<bool> cancel = null
    ) {
      byte[] buf = new byte[BUFSIZ];

      DateTime dt0 = DateTime.Now;
      long ivlcnt = 0;

      long total = new FileInfo (sourceFileName).Length;
      long count = 0;

      using (var threadProgress = new ThreadProgressPerMille (report)) {
        using var fsRd = new FileStream (
          sourceFileName,
          FileMode.Open,
          FileAccess.Read,
          FileShare.Read,
          BUFSIZ,
          FileOptions.SequentialScan);
        using var fsWr = new FileStream (
          destFileName,
          overwrite ? FileMode.Create : FileMode.CreateNew,
          FileAccess.Write,
          FileShare.None,
          BUFSIZ,
          FileOptions.SequentialScan);

        while (true) {
          if (cancel?.Invoke () ?? false)
            return false;

          int read = readBlock (fsRd, buf, BUFSIZ);
          if (read <= 0)
            break;

          callout?.ProcessBuffer (buf, read, count);

          fsWr.Write (buf, 0, read);

          count += read;
          DateTime dt = DateTime.Now;
          long tot_ms = (int)(dt - dt0).TotalMilliseconds;
          long q = tot_ms / IVL_MS;
          if (q <= ivlcnt)
            continue;

          ivlcnt = q;
          if (total > 0)
            threadProgress.Report ((double)count / total);
        }
      }
      return true;
    }

    private static int readBlock (FileStream stream, byte[] buffer, int bytesToRead) {
      int totalRead = 0;
      while (totalRead < bytesToRead) {
        int n = stream.Read (buffer, totalRead, bytesToRead - totalRead);
        if (n <= 0)
          break;
        totalRead += n;
      }
      return totalRead;
    }
  }
}
