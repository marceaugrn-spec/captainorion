# Traduit les vrais shaders du projet pour le banc d'essai (WebGL) : HLSL -> SPIR-V (dxc) -> GLSL (spirv-cross).
#   python3 traduire.py <dossier de dxc> <dossier BuiltInPackages d'Unity> <sortie.json>
import re, sys, os, shutil, subprocess, json, tempfile, concurrent.futures as cf
DXC, PK, SORTIE = sys.argv[1:4]; R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Motel/Rendu/'); T = tempfile.mkdtemp(); os.makedirs(T + '/Packages')
# repère d'écran d'OpenGL (celui de WebGL et de la version d'essai) : on ne change que ces trois définitions
NOYAU = T + '/Packages/com.unity.render-pipelines.core'; shutil.copytree(f'{PK}/com.unity.render-pipelines.core', NOYAU, ignore=lambda d, n: [x for x in n if not os.path.isdir(d + '/' + x) and not x.endswith(('.hlsl', '.cs.hlsl', '.shader'))]); v = NOYAU + '/ShaderLibrary/API/Vulkan.hlsl'; t = open(v).read()
for a, b in (('UNITY_UV_STARTS_AT_TOP', '0'), ('UNITY_REVERSED_Z', '0'), ('UNITY_NEAR_CLIP_VALUE', '(-1.0)')): t = re.sub(r'#define ' + a + r'\b.*', f'#define {a} {b}', t)
os.chmod(v, 0o644); open(v, 'w').write(t)
for p in ('universal', 'universal-config'): os.symlink(f'{PK}/com.unity.render-pipelines.{p}', f'{T}/Packages/com.unity.render-pipelines.{p}')
def passes(f):
    t = open(f).read(); inc = ''.join(re.findall(r'HLSLINCLUDE(.*?)ENDHLSL', t, re.S)); return [(inc, b) for b in re.findall(r'HLSLPROGRAM(.*?)ENDHLSL', t, re.S)]
O = ['_MAIN_LIGHT_SHADOWS', '_SHADOWS_SOFT', '_SHADOWS_SOFT_MEDIUM']; LUT = PK + '/com.unity.render-pipelines.universal/Shaders/PostProcessing/LutBuilderHdr.shader'
W = {'decor': ('Decor', 0, O), 'mobile': ('Decor', 0, O + ['_DYNAMIQUE']), 'decor_ombre': ('Decor', 1, []), 'terrain': ('Terrain', 0, O), 'sapin': ('Sapin', 0, O), 'sapin_ombre': ('Sapin', 1, []), 'glace': ('Glace', 0, O), 'lumineux': ('Lumineux', 0, O), 'enseigne': ('Lumineux', 0, O + ['_IMAGE']), 'verre': ('Verre', 0, []), 'flamme': ('Flamme', 0, []), 'ciel': ('Ciel', 0, []), 'flocons': ('Flocons', 0, []), 'volume0': ('Volume', 0, O[:1]), 'volume1': ('Volume', 1, []), 'volume2': ('Volume', 2, []), 'lut': (LUT, 0, ['_TONEMAP_ACES'])}
def un(j):
    n, stage = j; f, k, defs = W[n]; inc, b = passes(f if '/' in f else R + f + '.shader')[k]; e = re.search(r'#pragma ' + ('vertex' if stage == 'v' else 'fragment') + r' (\w+)', b)[1]; h = f'{T}/{n}_{stage}.hlsl'; open(h, 'w').write(re.sub(r'#pragma .*', '', inc + '\n' + b)); s = h[:-4] + 'spv'
    c = [DXC + '/bin/dxc', '-T', ('vs' if stage == 'v' else 'ps') + '_6_0', '-E', e, '-spirv', '-HV', '2018', '-Vd', '-Wno-everything', '-fvk-use-gl-layout', '-I', T, '-I', R, '-Fo', s, h]
    for d in ['SHADER_API_VULKAN=1', 'UNITY_VERSION=60003', 'UNITY_BUILTINS_WITH_WORLDTOOBJECTARRAYArray=unity_Builtins0Array', 'UNITY_COMPILER_DXC=1', 'SHADER_TARGET=45', 'UNITY_NO_DXT5nm=1', 'SHADER_STAGE_' + ('VERTEX' if stage == 'v' else 'FRAGMENT') + '=1'] + [d + '=1' for d in defs]: c += ['-D', d]
    r = subprocess.run(c, capture_output=True, text=True, env={**os.environ, 'LD_LIBRARY_PATH': DXC + '/lib'})
    if r.returncode: return n, stage, None, r.stderr[:900]
    r = subprocess.run(['spirv-cross', s, '--es', '--version', '300', '--no-420pack-extension'], capture_output=True, text=True); g = r.stdout
    if r.returncode or not g: return n, stage, None, r.stderr[:900]
    g = re.sub(r'\bout_var_(?!SV_)', 'v_', g) if stage == 'v' else re.sub(r'\bin_var_', 'v_', g); g = re.sub(r'\bin_var_', 'a_', g) if stage == 'v' else g
    g = re.sub(r'layout\(location = \d+\) (?=(flat |centroid )?(in|out) (highp |mediump )?\w+ v_)', '', g); return n, stage, re.sub(r'\bmediump\b', 'highp', g), None
S = {}; rate = 0
with cf.ThreadPoolExecutor(6) as ex:
    for n, s, g, err in ex.map(un, [(n, s) for n in W for s in 'vf']):
        if err: rate += 1; print(n, s, err)
        else: S.setdefault(n, {})[s] = g
json.dump(S, open(SORTIE, 'w')); print(len(S), 'shaders,', rate, 'erreur(s)'); sys.exit(rate > 0)
