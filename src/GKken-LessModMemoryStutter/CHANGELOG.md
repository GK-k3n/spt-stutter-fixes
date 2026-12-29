# Changelog

## 0.9.0

First public version, for SPT 5.0.0 and 5.0.1.

- Replaces one function of the shared mod runtime (Il2CppInterop) so that it no longer creates garbage on every call from the game into a mod class.
- Clears the mods' garbage in small portions during raids.
- Checks the original code before patching and leaves it alone if it is not as expected.
- Known limits: not tested on native Windows, and the released file not yet in a normal game with a picture.
