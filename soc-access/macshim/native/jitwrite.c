// The one native function the Mac shim needs: write bytes into Mono's JIT-compiled code on an
// arm64 Mac. Mono maps its code with MAP_JIT, so the pages cannot be made writable through
// mprotect (EACCES either way); a thread makes them writable for itself with
// pthread_jit_write_protect_np(0), and while it is in that state it cannot EXECUTE JIT code, so
// the toggle can only wrap a native copy - a managed caller that toggled and then returned into
// JIT-compiled code faulted at the return (measured 2026-09-15). Hence C: toggle, copy, toggle
// back, invalidate the instruction cache for the bytes just written.
#include <stddef.h>
#include <string.h>
#include <pthread.h>
#include <libkern/OSCacheControl.h>

void socaccess_jit_write(void *dst, const void *src, size_t length)
{
    pthread_jit_write_protect_np(0);
    memcpy(dst, src, length);
    pthread_jit_write_protect_np(1);
    sys_icache_invalidate(dst, length);
}
