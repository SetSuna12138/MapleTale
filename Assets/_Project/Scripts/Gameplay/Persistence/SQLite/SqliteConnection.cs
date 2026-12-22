using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Game.Gameplay.Inventory
{
    internal sealed class SqliteConnection : IDisposable
    {
        private IntPtr _handle;
        private const CallingConvention C = CallingConvention.Cdecl;
        private const string Lib = "sqlite3";

        [DllImport(Lib, CallingConvention = C)] private static extern int sqlite3_open(byte[] path, out IntPtr db);
        [DllImport(Lib, CallingConvention = C)] private static extern int sqlite3_close(IntPtr db);
        [DllImport(Lib, CallingConvention = C)] private static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        [DllImport(Lib, CallingConvention = C)] private static extern IntPtr sqlite3_errmsg(IntPtr db);
        [DllImport(Lib, CallingConvention = C)] private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int size, out IntPtr stmt, IntPtr tail);
        [DllImport(Lib, CallingConvention = C)] private static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Lib, CallingConvention = C)] private static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(Lib, CallingConvention = C)] private static extern long sqlite3_column_int64(IntPtr stmt, int i);
        [DllImport(Lib, CallingConvention = C)] private static extern IntPtr sqlite3_column_text(IntPtr stmt, int i);
        [DllImport(Lib, CallingConvention = C)] private static extern int sqlite3_bind_int64(IntPtr stmt, int i, long value);
        [DllImport(Lib, CallingConvention = C)] private static extern int sqlite3_bind_text(IntPtr stmt, int i, byte[] value, int size, IntPtr destructor);

        public SqliteConnection(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try
            {
                Check(sqlite3_open(Utf8(path), out _handle));
                Check(sqlite3_busy_timeout(_handle, 500));
                Execute("PRAGMA foreign_keys=ON");
            }
            catch { Dispose(); throw; }
        }

        private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text + "\0");
        private void Check(int rc)
        {
            if (rc != 0) throw new IOException($"SQLite {rc}: {Marshal.PtrToStringUTF8(sqlite3_errmsg(_handle))}");
        }

        public static long Number(IntPtr row, int column) => sqlite3_column_int64(row, column);
        public static string Text(IntPtr row, int column) => Marshal.PtrToStringUTF8(sqlite3_column_text(row, column));
        public void Execute(string sql, params object[] args) => Query(sql, null, args);

        public void Query(string sql, Action<IntPtr> read, params object[] args)
        {
            Check(sqlite3_prepare_v2(_handle, Utf8(sql), -1, out var stmt, IntPtr.Zero));
            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] is string text)
                        Check(sqlite3_bind_text(stmt, i + 1, Utf8(text), -1, new IntPtr(-1)));
                    else Check(sqlite3_bind_int64(stmt, i + 1, Convert.ToInt64(args[i])));
                }
                int result;
                while ((result = sqlite3_step(stmt)) == 100) read?.Invoke(stmt);
                if (result != 101) Check(result);
            }
            finally { sqlite3_finalize(stmt); }
        }

        public void Dispose()
        {
            if (_handle != IntPtr.Zero) sqlite3_close(_handle);
            _handle = IntPtr.Zero;
        }
    }
}
