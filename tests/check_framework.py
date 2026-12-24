"""Check the final binaries after a cross-build, before attaching them to GitHub.

Run from the project root with Python 3 and ikdasm on PATH:
    python3 tests/check_framework.py
Or specify the disassembler, e.g. python3 tests/check_framework.py mono /path/to/ikdasm.exe
The packaging tests separately check that both embedded launchers match obj/.
"""
from pathlib import Path
import re
import subprocess
import sys

# Mono can bind these calls to newer overloads absent from .NET Framework 4.8.
CALL = re.compile(r'System\.String::(TrimEnd|TrimStart|Trim|Split)\(\s*char(?=[,)])')
TARGETS = ('dist/Hellmode-Coop-Setup.exe', 'dist/Hellmode-Coop-Update.exe',
           'obj/Start-Hellmode-Coop.exe')


def main():
    disassembler = sys.argv[1:] or ['ikdasm']
    failed = False
    for name in TARGETS:
        il = subprocess.check_output(disassembler + [str(Path(name))]).decode('utf-8', 'replace')
        if '.assembly extern mscorlib' not in il or 'System.String::' not in il:
            raise RuntimeError('Could not read managed instructions from ' + name)
        problems = sorted(set(CALL.findall(il)))
        if problems:
            print('FAIL', name, 'unsupported char overloads:', ', '.join(problems))
            failed = True
        else:
            print('PASS', name, 'string overloads')
    return int(failed)


if __name__ == '__main__':
    sys.exit(main())
