using System;
using System.Reflection;
using System.Runtime.InteropServices;
using MonoMod.RuntimeDetour;
using MonoMod.RuntimeDetour.Platforms;

namespace SongsOfConquestAccess.MacShim
{
    /// <summary>
    /// MonoMod's native detour platform for the arm64 Mac, where JIT-compiled code is never
    /// writable through mprotect.
    ///
    /// MonoMod 22 (the one BepInEx 5 ships) makes a method's code writable by asking mprotect for
    /// read, write and execute together, and writes the trampoline from managed code. This Mono
    /// maps its code with MAP_JIT (it imports pthread_jit_write_protect_np), so mprotect answers
    /// EACCES to that and to plain read-write alike, and the write faults. A MAP_JIT page is
    /// written by the thread that first makes the JIT pages writable for itself - and a thread in
    /// that state cannot execute JIT code, so the toggle can only wrap a native copy, never a
    /// managed one. Every write MonoMod would make to a code page is therefore taken here, made
    /// into a heap buffer first, and copied over by <c>socaccess_jit_write</c> in
    /// libSongsOfConquest.Access.MacShim.dylib (native/jitwrite.c): toggle, memcpy, toggle back,
    /// instruction cache invalidated. The protection calls become no-ops, and MonoMod's own ARM
    /// instruction cache flush is switched off, because it works by executing a byte array on the
    /// managed heap, which no arm64 Mac allows.
    ///
    /// Everything else - what the trampoline looks like, where it goes - is the ARM platform's own;
    /// its arm64 trampoline is position independent, so building it in a buffer changes nothing.
    /// </summary>
    public sealed class MacDetourPlatform : IDetourNativePlatform
    {
        private const string LibSystem = "/usr/lib/libSystem.B.dylib";
        private const int RtldNow = 2;

        [DllImport(LibSystem)]
        private static extern IntPtr dlopen(string path, int mode);

        [DllImport(LibSystem)]
        private static extern IntPtr dlsym(IntPtr handle, string symbol);

        [DllImport(LibSystem)]
        private static extern IntPtr dlerror();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void JitWrite(IntPtr dst, IntPtr src, UIntPtr length);

        private readonly DetourNativeARMPlatform _inner;
        private readonly JitWrite _write;
        private readonly uint[] _sizes;

        /// <param name="nativeLibraryPath">The full path of libSongsOfConquest.Access.MacShim.dylib.</param>
        public MacDetourPlatform(string nativeLibraryPath)
        {
            IntPtr handle = dlopen(nativeLibraryPath, RtldNow);
            if (handle == IntPtr.Zero)
            {
                throw new InvalidOperationException("dlopen failed for " + nativeLibraryPath + ": " + Marshal.PtrToStringAnsi(dlerror()));
            }

            IntPtr symbol = dlsym(handle, "socaccess_jit_write");
            if (symbol == IntPtr.Zero)
            {
                throw new InvalidOperationException("socaccess_jit_write is missing from " + nativeLibraryPath);
            }

            _write = (JitWrite)Marshal.GetDelegateForFunctionPointer(symbol, typeof(JitWrite));
            _inner = new DetourNativeARMPlatform { ShouldFlushICache = false };
            // The byte count of each detour type, the ARM platform's own table (private).
            FieldInfo sizes = typeof(DetourNativeARMPlatform).GetField("DetourSizes", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            _sizes = sizes == null ? null : sizes.GetValue(null) as uint[];
            if (_sizes == null)
            {
                throw new InvalidOperationException("DetourNativeARMPlatform.DetourSizes is gone; the shim needs another way to size a copy");
            }
        }

        public NativeDetourData Create(IntPtr from, IntPtr to, byte? type)
        {
            return _inner.Create(from, to, type);
        }

        public void Free(NativeDetourData detour)
        {
            _inner.Free(detour);
        }

        /// <summary>The trampoline, built by the ARM platform into a heap buffer and copied onto
        /// the method natively.</summary>
        public void Apply(NativeDetourData detour)
        {
            IntPtr buffer = Marshal.AllocHGlobal((int)detour.Size);
            try
            {
                NativeDetourData staged = detour;
                staged.Method = buffer;
                _inner.Apply(staged);
                _write(detour.Method, buffer, (UIntPtr)detour.Size);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>A backup (code to heap) or a restore (heap to code): the read is the ARM
        /// platform's, the write onto the destination is native, whatever the destination is - the
        /// toggle costs nothing on a heap page.</summary>
        public void Copy(IntPtr src, IntPtr dst, byte type)
        {
            uint size = type < _sizes.Length ? _sizes[type] : 0;
            if (size == 0)
            {
                _inner.Copy(src, dst, type);
                return;
            }

            IntPtr buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                _inner.Copy(src, buffer, type);
                _write(dst, buffer, (UIntPtr)size);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        public IntPtr MemAlloc(uint size)
        {
            return _inner.MemAlloc(size);
        }

        public void MemFree(IntPtr ptr)
        {
            _inner.MemFree(ptr);
        }

        // Protection is the writer's business on every write; nothing to do ahead of it.
        public void MakeWritable(IntPtr src, uint size)
        {
        }

        public void MakeExecutable(IntPtr src, uint size)
        {
        }

        public void MakeReadWriteExecutable(IntPtr src, uint size)
        {
        }

        public void FlushICache(IntPtr src, uint size)
        {
            // The writer invalidated what it wrote; an arm64 Mac allows nothing else to be executed.
        }
    }
}
