"""Check a RedBlade+ firmware artifact; --update refreshes build metadata."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import struct
import subprocess
from check_fn_map import check as check_fn

ROOT=Path(__file__).resolve().parents[1]


def require_absent(*paths):
    # Published assets are never overwritten; Full and Core may share an output folder.
    existing = [str(p) for p in paths if p.exists()]
    if existing:
        raise FileExistsError('Release asset already exists: ' + ', '.join(existing))


def require_version(actual, expected):
    if actual is None:
        raise ValueError('Executable has no version resource')
    if actual.split('.')[:3] != expected.split('.'):
        raise ValueError(f'Executable version {actual} differs from project version {expected}')


def file_version(path):
    # Windows FileVersion resource (Studio's assembly version), or None.
    import ctypes
    from ctypes import wintypes
    api = ctypes.WinDLL('version')
    size = api.GetFileVersionInfoSizeW(str(path), None)
    if not size:
        return None
    data = ctypes.create_string_buffer(size)
    if not api.GetFileVersionInfoW(str(path), 0, size, data):
        return None
    info, length = ctypes.c_void_p(), wintypes.UINT()
    if not api.VerQueryValueW(data, '\\', ctypes.byref(info), ctypes.byref(length)) or length.value < 52:
        return None
    words = ctypes.cast(info, ctypes.POINTER(wintypes.DWORD))
    ms, ls = words[2], words[3]  # VS_FIXEDFILEINFO.dwFileVersionMS / LS
    return f'{ms >> 16}.{ms & 0xFFFF}.{ls >> 16}.{ls & 0xFFFF}'


def write_sha256sums(path, files):
    # LF only: `sha256sum -c` on Linux treats a CR as part of the file name.
    path.write_bytes(''.join(f'{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.name}\n' for p in files).encode('utf-8'))


def ram_usage(elf, nm_tool='arm-none-eabi-nm'):
    report=subprocess.check_output([str(nm_tool),'-n',str(elf)],text=True)
    symbols={name:int(address,16) for address,name in re.findall(r'^([0-9a-fA-F]+)\s+\w\s+(\S+)',report,re.M)}
    base,end=symbols['__heap_base__'],symbols['__heap_end__']
    remaining=end-base
    assert 0x20000000<=base<=end==0x20002000 and remaining>=64, 'Less than 64 usable bytes of unassigned SRAM; heap alignment and reserved stacks are counted separately'
    return dict(ram_bytes_including_reserved_stacks=base-0x20000000,ram_remaining_bytes=remaining)


def validate(root=ROOT, elf=None, size_tool='arm-none-eabi-size', compiler='arm-none-eabi-gcc', update=False, nm_tool='arm-none-eabi-nm'):
    check_fn(root)
    config=(root/'firmware/aurora_via/config.h').read_text(encoding='utf-8')
    version='v'+'.'.join(re.search(r'#define REDBLADE_VERSION_'+part+r'\s+(\d+)',config).group(1) for part in ('MAJOR','MINOR','PATCH'))
    path=root/'dist/manifest.json';manifest=json.loads(path.read_text(encoding='utf-8'))
    binary=(root/'dist/redblade-fs-aurora-via.bin').read_bytes()
    assert len(binary)==65536 and binary[-4:]==bytes.fromhex('5555aaaa'), 'Wrong Sonix image size/flag'
    stack,reset=struct.unpack_from('<II',binary)
    assert 0x20000000<stack<=0x20002000 and reset&1 and reset<65532, 'Unexpected ARM vector table'
    values=dict(release=version,binary_bytes=len(binary),sha256=hashlib.sha256(binary).hexdigest())
    if elf:
        values.update(ram_usage(elf,nm_tool))
    if update:
        manifest.update(values)
        native=root/'dist/redblade-plus-benchmark-windows.exe'
        if native.is_file(): manifest['native_benchmark']['sha256']=hashlib.sha256(native.read_bytes()).hexdigest()
        manifest['toolchain']=subprocess.check_output([str(compiler),'--version'],text=True).splitlines()[0]
        path.write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
        sums=root/'dist/SHA256SUMS'
        lines=[line for line in sums.read_text(encoding='utf-8').splitlines() if not line.endswith('redblade-fs-aurora-via.bin')]
        sums.write_text(values['sha256']+'  redblade-fs-aurora-via.bin\n'+''.join(line+'\n' for line in lines),encoding='utf-8')
    for name,value in values.items(): assert manifest[name]==value, f'Manifest mismatch: {name}'
    assert manifest['ram_bytes_including_reserved_stacks']+manifest['ram_remaining_bytes']==8192
    assert manifest['ram_remaining_bytes']>=64
    assert manifest['led_count']==109 and manifest['qmk_commit']=='62973ee48a976c6f7cc6d4f7b198bd48a2fdfe60'
    expected=(root/'dist/SHA256SUMS').read_text(encoding='utf-8').split()[0]
    assert expected==values['sha256']
    native=root/'dist/redblade-plus-benchmark-windows.exe'
    if native.is_file(): assert hashlib.sha256(native.read_bytes()).hexdigest()==manifest['native_benchmark']['sha256']
    return manifest


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--elf',type=Path)
    parser.add_argument('--size-tool',default='arm-none-eabi-size')
    parser.add_argument('--nm-tool',default='arm-none-eabi-nm')
    parser.add_argument('--compiler',default='arm-none-eabi-gcc')
    parser.add_argument('--update',action='store_true')
    args=parser.parse_args()
    if args.update and not args.elf: parser.error('--update requires the compiled --elf')
    result=validate(elf=args.elf,size_tool=args.size_tool,compiler=args.compiler,update=args.update,nm_tool=args.nm_tool)
    print(json.dumps({key:result[key] for key in ('release','sha256','binary_bytes','ram_remaining_bytes')}))
