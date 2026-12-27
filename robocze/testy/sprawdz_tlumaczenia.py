# Sprawdza, czy kazdy tekst programu ma pare w Lang.cs i czy tlumaczenia pasuja do oryginalow.
import collections, glob, os, re, sys
src = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'aplikacja')
read = lambda p: open(os.path.join(src, p), encoding='utf-8').read()
STR = r'"((?:[^"\\\n]|\\.)*)"'
pairs = re.findall(r'\{ ' + STR + ', ' + STR + r' \}', read('Lang.cs'))
pl = {a: b for a, b in pairs}
bad = []
for a, n in collections.Counter(a for a, b in pairs).items():
    if n > 1: bad.append('dwa razy: ' + a)
for a, b in pairs:
    if sorted(re.findall(r'\{\d\}', a)) != sorted(re.findall(r'\{\d\}', b)): bad.append('inne {n}: ' + a)
    if a.count('\\n') != b.count('\\n') or a.count('|') != b.count('|'): bad.append('inny uklad: ' + a)
    if (a[:1] == ' ') != (b[:1] == ' ') or (a[-1:] == ' ') != (b[-1:] == ' '): bad.append('odstep: ' + a)
    if re.search('[ąćęłńóśźż„]', b, re.I): bad.append('polskie znaki w tlumaczeniu: ' + b)
used = set()
# Teksty, ktorych sie nie tlumaczy: nazwa jezyka i slowa do rozpoznawania jezyka dokumentu.
skip = {'Język: polski', 'ąęłśżźćńó', ' się ', ' że '}
for f in glob.glob(os.path.join(src, '*.cs')):
    if f.endswith('Lang.cs'): continue
    for m in re.finditer(r'//[^\n]*|@"(?:[^"]|"")*"|' + STR, open(f, encoding='utf-8').read()):
        t = m.group(1)
        if t is None: continue
        if t in pl: used.add(t)
        elif re.search('[ąćęłńóśźż„]', t, re.I) and t not in skip: bad.append(os.path.basename(f) + ' bez tlumaczenia: ' + t)
        before = m.string[max(0, m.start() - 4):m.start()]
        if before in ('L.T(', 'L.F(') and t not in pl: bad.append(os.path.basename(f) + ' brak w Lang.cs: ' + t)
for f in glob.glob(os.path.join(src, '*.xaml')):
    for t in re.findall(r'(?<![\w.])(?:Title|Text|Content|ToolTip|Tag|AutomationProperties\.Name)="([^"{&]+)"', open(f, encoding='utf-8').read()):
        if t in pl: used.add(t)
        elif re.search(r'[^\W\d_]{2}', t) and t != 'PDF Reader': bad.append(os.path.basename(f) + ' bez tlumaczenia: ' + t)
bad += ['nieuzywane: ' + a for a in pl if a not in used]
print('\n'.join('BLAD  ' + b for b in bad))
print('tlumaczenia: ' + ('BLEDOW: %d' % len(bad) if bad else 'WSZYSTKO OK (%d tekstow)' % len(pairs)))
sys.exit(1 if bad else 0)
