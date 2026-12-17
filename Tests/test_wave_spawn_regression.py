import pathlib
import unittest

SOURCE = pathlib.Path(__file__).resolve().parents[1] / 'Assets/Scripts/WaveDirector.cs'

class WaveSpawnRegression(unittest.TestCase):
    def test_wave_spawn_never_activates_unchecked_clone_at_template_position(self):
        source = SOURCE.read_text(encoding='utf-8')
        wave = source[source.index('    void SpawnWave()'):source.index('    void OnGUI()')]
        self.assertIn('Physics.CheckBox', wave, 'wave spawning must check candidate volume against physics')
        self.assertIn('enemy.transform.position =', wave, 'spawn must set a checked candidate position')
        self.assertIn('Physics.SyncTransforms()', wave, 'same-frame spawned colliders must enter physics queries')

if __name__ == '__main__':
    unittest.main()
