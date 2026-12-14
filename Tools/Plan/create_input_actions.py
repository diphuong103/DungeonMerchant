"""Generate the initial authored input asset. Run only when creating the asset."""
import json
import pathlib
import uuid

root = pathlib.Path(__file__).resolve().parents[2]
target = root / 'Assets/Game/Resources/GameInput.inputactions'
if target.exists():
    raise SystemExit('Existing input asset is preserved. Edit it in Unity.')


def identity(name):
    return str(uuid.uuid5(uuid.NAMESPACE_URL, 'DungeonMerchant/Input/' + name))


maps = []
for map_name, entries in {
    'Gameplay': {
        'Move': [], 'Attack': ['<Mouse>/leftButton'], 'WeaponSkill': ['<Mouse>/rightButton'],
        'Interact': ['<Keyboard>/f'], 'Sprint': ['<Keyboard>/leftCtrl', '<Keyboard>/rightCtrl'],
        'Dodge': ['<Keyboard>/leftShift'], 'Jump': ['<Keyboard>/space'],
        'SwapWeapon': ['<Keyboard>/x', '<Mouse>/scroll/up', '<Mouse>/scroll/down'],
        **{f'Skill{i+1}': [f'<Keyboard>/{key}'] for i, key in enumerate('qert')},
        **{f'QuickItem{i}': [f'<Keyboard>/digit{i}'] for i in range(1, 5)},
    },
    'UI': {
        'Cancel': ['<Keyboard>/escape'], 'Inventory': ['<Keyboard>/b'],
        'Character': ['<Keyboard>/tab'], 'Map': ['<Keyboard>/n'], 'Pause': ['<Keyboard>/p'],
        'Point': ['<Mouse>/position'], 'Scroll': ['<Mouse>/scroll'],
        'ConfirmTarget': ['<Mouse>/leftButton'], 'CancelTarget': ['<Mouse>/rightButton'],
        **{f'AssignSkill{i+1}': [f'<Keyboard>/{key}'] for i, key in enumerate('qert')},
    },
}.items():
    actions, bindings = [], []

    def bind(action, path, name='', composite=False, part=False):
        bindings.append(dict(name=name, id=identity(f'{map_name}/{action}/{len(bindings)}'), path=path,
                             interactions='', processors='', groups='KeyboardMouse', action=action,
                             isComposite=composite, isPartOfComposite=part))

    for name, paths in entries.items():
        vector = name in ('Move', 'Point', 'Scroll')
        actions.append(dict(name=name, type='Value' if name == 'Move' else 'PassThrough' if vector else 'Button',
                            id=identity(f'{map_name}/{name}'), expectedControlType='Vector2' if vector else 'Button',
                            processors='', interactions='', initialStateCheck=vector))
        if name == 'Move':
            for keys in [('w', 's', 'a', 'd'), ('upArrow', 'downArrow', 'leftArrow', 'rightArrow')]:
                bind(name, '2DVector', 'WASD' if keys[0] == 'w' else 'Arrows', composite=True)
                for part, key in zip(('up', 'down', 'left', 'right'), keys):
                    bind(name, '<Keyboard>/' + key, part, part=True)
        for path in paths:
            bind(name, path)
    maps.append(dict(name=map_name, id=identity(map_name), actions=actions, bindings=bindings))
target.write_text(json.dumps(dict(name='GameInput', maps=maps, controlSchemes=[]), indent=2) + '\n', encoding='utf-8')
