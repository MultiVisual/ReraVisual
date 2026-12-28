// The window's side: find the game, load this program into it, ask it to leave.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace FoxVisuals
{
    /// <summary>Names through which the window and the game talk to each other.</summary>
    static class Signals
    {
        public static string On(int pid) { return "Local\\ReraVisual_on_" + pid; }
        public static string Off(int pid) { return "Local\\ReraVisual_off_" + pid; }

        public static bool Exists(string name)
        {
            EventWaitHandle handle;
            try { if (!EventWaitHandle.TryOpenExisting(name, out handle)) return false; }
            catch (UnauthorizedAccessException) { return true; }
            handle.Dispose();
            return true;
        }
    }

    class UserError : Exception
    {
        public UserError(string message) : base(message) { }
    }

    static class Injector
    {
        const uint Access = 0x0002 | 0x0008 | 0x0010 | 0x0020 | 0x0400; // thread, memory, process information

        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr VirtualAllocEx(IntPtr process, IntPtr address, IntPtr size, uint type, uint protect);
        [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr process, IntPtr address, IntPtr size, uint type);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteProcessMemory(IntPtr process, IntPtr address, byte[] data, IntPtr size, IntPtr written);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] data, IntPtr size, IntPtr read);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateRemoteThread(IntPtr process, IntPtr security, IntPtr stack, IntPtr start, IntPtr argument, uint flags, IntPtr id);
        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
        [DllImport("kernel32.dll")] static extern bool GetExitCodeThread(IntPtr thread, out int code);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr module, string name);

        public static int FindGame()
        {
            Process[] found = Process.GetProcessesByName("Terraria");
            int pid = found.Length > 0 ? found[0].Id : 0;
            foreach (Process p in found) p.Dispose();
            return pid;
        }

        public static bool IsConnected(int pid) { return Signals.Exists(Signals.On(pid)); }

        /// <summary>
        /// A file loaded into the game stays busy until the game closes, so the game gets a temporary copy
        /// and the program itself can be moved or deleted at any time.
        /// </summary>
        static string Copy(int pid, string program)
        {
            string folder = Path.Combine(Path.GetTempPath(), "ReraVisual");
            string copy = Path.Combine(folder, "core_" + pid + "_" + typeof(Injector).Assembly.GetName().Version + ".dll");
            try
            {
                Directory.CreateDirectory(folder);
                foreach (string old in Directory.GetFiles(folder, "core_*.dll"))
                    try { File.Delete(old); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                if (!File.Exists(copy)) File.WriteAllBytes(copy, File.ReadAllBytes(program)); // not File.Copy: it would keep the "from the internet" mark
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                throw new UserError("Не получилось подготовить файлы: " + e.Message);
            }
            return copy;
        }

        public static void Connect(int pid, string program)
        {
            IntPtr process = OpenProcess(Access, false, pid);
            if (process == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                throw new UserError(error == 5
                    ? "Windows не дала доступ к игре. Если Terraria запущена от администратора, запусти от администратора и эту программу."
                    : "Не получилось открыть игру: " + new Win32Exception(error).Message);
            }
            try
            {
                int code = Call(process, Copy(pid, program), "on");
                if (code == 2) throw new UserError("Игра ещё загружается. Дождись главного меню и попробуй снова.");
                if (code != 1) throw new UserError("Визуалы не запустились. Нужна Terraria 1.4.6.2, подробности в FoxVisuals.log в папке игры.");
            }
            finally { CloseHandle(process); }
        }

        /// <summary>The game removes the visuals itself on its next tick.</summary>
        public static void Disconnect(int pid)
        {
            try
            {
                EventWaitHandle stop;
                if (!EventWaitHandle.TryOpenExisting(Signals.Off(pid), out stop)) return;
                using (stop) stop.Set();
            }
            catch (UnauthorizedAccessException) { throw new UserError("Игра запущена от администратора: запусти от администратора и эту программу."); }
            for (int i = 0; i < 100; i++)
            {
                if (!IsConnected(pid)) return;
                Thread.Sleep(50);
            }
            throw new UserError("Игра не отвечает. Разверни её и попробуй снова.");
        }

        /// <summary>
        /// A small x86 program inside the game: loads mscoree, takes the running .NET 4 and calls
        /// ICLRRuntimeHost::ExecuteInDefaultAppDomain(assembly, type, method, argument).
        /// </summary>
        static byte[] Build(int address, string assembly, string argument, out int resultAt)
        {
            const int DataOffset = 512;
            var data = new List<byte>();
            Func<byte[], int> put = bytes =>
            {
                int at = address + DataOffset + data.Count;
                data.AddRange(bytes);
                while (data.Count % 4 != 0) data.Add(0);
                return at;
            };
            Func<string, int> wide = s => put(Encoding.Unicode.GetBytes(s + "\0"));

            int host = put(new byte[4]), result = put(new byte[4]);
            int library = wide("mscoree.dll"), bind = put(Encoding.ASCII.GetBytes("CorBindToRuntimeEx\0")), version = wide("v4.0.30319");
            int clsid = put(new Guid("90F1A06E-7712-4762-86B5-7A5EBA6BDB02").ToByteArray());
            int iid = put(new Guid("90F1A06C-7712-4762-86B5-7A5EBA6BDB02").ToByteArray());
            int path = wide(assembly), type = wide("FoxVisuals.Payload"), method = wide("Start"), arg = wide(argument);
            IntPtr kernel = GetModuleHandle("kernel32.dll");

            var code = new List<byte>();
            Action<int> push = v => { code.Add(0x68); code.AddRange(BitConverter.GetBytes(v)); };
            Action<string> callKernel = name =>
            {
                code.Add(0xB8); code.AddRange(BitConverter.GetBytes(GetProcAddress(kernel, name).ToInt32())); // mov eax, address
                code.AddRange(new byte[] { 0xFF, 0xD0 });                                                     // call eax
            };
            code.AddRange(new byte[] { 0x56, 0x57 });             // push esi; push edi
            push(library); callKernel("LoadLibraryW");
            push(bind); code.Add(0x50); callKernel("GetProcAddress");
            push(host); push(iid); push(clsid); push(0); push(0); push(version);
            code.AddRange(new byte[] { 0xFF, 0xD0 });             // call CorBindToRuntimeEx
            code.AddRange(new byte[] { 0x85, 0xC0, 0x78, 0 });    // test eax, eax; js end
            int jump1 = code.Count - 1;
            code.AddRange(new byte[] { 0x8B, 0x35 }); code.AddRange(BitConverter.GetBytes(host)); // mov esi, [host]
            code.AddRange(new byte[] { 0x8B, 0x3E, 0x56, 0xFF, 0x57, 0x0C });                     // host->Start()
            code.AddRange(new byte[] { 0x85, 0xC0, 0x78, 0 });
            int jump2 = code.Count - 1;
            push(result); push(arg); push(method); push(type); push(path);
            code.AddRange(new byte[] { 0x56, 0xFF, 0x57, 0x2C }); // host->ExecuteInDefaultAppDomain(...)
            code[jump1] = (byte)(code.Count - jump1 - 1);
            code[jump2] = (byte)(code.Count - jump2 - 1);
            code.AddRange(new byte[] { 0x5F, 0x5E, 0xC2, 0x04, 0x00 }); // pop edi; pop esi; ret 4

            var block = new byte[DataOffset + data.Count];
            code.CopyTo(block);
            data.CopyTo(block, DataOffset);
            resultAt = result;
            return block;
        }

        static int Call(IntPtr process, string assembly, string argument)
        {
            IntPtr memory = VirtualAllocEx(process, IntPtr.Zero, (IntPtr)8192, 0x3000, 0x40);
            if (memory == IntPtr.Zero) throw new UserError("Не получилось выделить память в игре.");
            bool finished = false;
            try
            {
                int resultAt;
                byte[] block = Build(memory.ToInt32(), assembly, argument, out resultAt);
                if (!WriteProcessMemory(process, memory, block, (IntPtr)block.Length, IntPtr.Zero)) throw new UserError("Не получилось записать визуалы в игру.");
                IntPtr thread = CreateRemoteThread(process, IntPtr.Zero, IntPtr.Zero, memory, IntPtr.Zero, 0, IntPtr.Zero);
                if (thread == IntPtr.Zero) throw new UserError("Игра не дала запустить визуалы.");
                int hr;
                finished = WaitForSingleObject(thread, 20000) == 0;
                GetExitCodeThread(thread, out hr);
                CloseHandle(thread);
                if (!finished) throw new UserError("Игра не ответила за 20 секунд.");
                if (hr < 0) throw new UserError("Не получилось запустить .NET внутри игры. Код: 0x" + hr.ToString("X8"));
                var result = new byte[4];
                ReadProcessMemory(process, (IntPtr)resultAt, result, (IntPtr)4, IntPtr.Zero);
                return BitConverter.ToInt32(result, 0);
            }
            finally
            {
                if (finished) VirtualFreeEx(process, memory, IntPtr.Zero, 0x8000);
            }
        }
    }
}
