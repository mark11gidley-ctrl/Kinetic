import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
const root=path.resolve(import.meta.dirname,'..');
const guid=file=>{
  const meta=path.join(root,file+'.meta');
  if(fs.existsSync(meta))return fs.readFileSync(meta,'utf8').match(/guid: (\w+)/)[1];
  const id=crypto.createHash('md5').update('M.ParkourTagArena.v1/'+file).digest('hex');
  let importer=file.endsWith('.cs')?'MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n':file.endsWith('.asset')?'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n':'DefaultImporter:\n  externalObjects: {}\n';
  if(file.endsWith('.asmdef'))importer='AssemblyDefinitionImporter:\n  externalObjects: {}\n';
  fs.writeFileSync(meta,`fileFormatVersion: 2\nguid: ${id}\n${importer}  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);return id;
};
for(const dir of ['Assets/_Project/Scripts/Arena','Assets/_Project/Scripts/ArenaEditor'])for(const name of fs.readdirSync(path.join(root,dir)))if(!name.endsWith('.meta'))guid(dir+'/'+name);
const script=guid('Assets/_Project/Scripts/Arena/ArenaSettings.cs');
const settings='Assets/_Project/Settings/ArenaSettings.asset';
fs.writeFileSync(path.join(root,settings),`%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: ${script}, type: 3}
  m_Name: ArenaSettings
  m_EditorClassIdentifier: ParkourTag.Arena::ParkourTag.Arena.ArenaSettings
  RoundSeconds: 120
  Countdown: 4
  TagRange: 1.65
  TagProtection: 2.5
  RescueSeconds: 1.5
  PotatoFuse: 18
  DashCooldown: 6
  DashImpulse: 12
  PickupRespawn: 16
  PickupDuration: 7
  RespawnFloor: -12
  BotRepathSeconds: 0.65
  BotJumpInterval: 1.2
  BotSprintSpeed: 8
  DefaultBots: 6
  MaxPlayers: 12
  Port: 7777
  SnapshotInterval: 0.05
  ClientTimeout: 8
  InputTimeout: 0.35
  MapHalfSize: 38
  SpawnClearance: 4
  Difficulty: 1
  Abilities: 1
  Pickups: 1
  Traversal: 1
  DoubleJump: 1
  Stamina: 1
  SlideBoost: 1
  TagCombos: 1
  Practice: 0
  RotateMaps: 0
  SpeedMultiplier: 1
  GravityMultiplier: 1
  ScoreLimit: 0
  ShieldSeconds: 3
  BlinkDistance: 7
  LeapSpeed: 12
  PulseSeconds: 7
  GrappleRange: 30
  GrapplePull: 24
  GrappleSeconds: 2.5
  GrappleCooldown: 8
  MaxStamina: 100
  SprintDrain: 14
  StaminaRegen: 20
  SkillCost: 25
  DoubleJumpCost: 18
  LaunchSpeed: 16
  SlowMultiplier: 0.55
  PortalCooldown: 3
  SlideBoostImpulse: 2.5
  SkillCooldowns:
  - 6
  - 12
  - 8
  - 10
  - 10
  - 8
`);
const scene='Assets/_Project/Scenes/TagArena.unity';
fs.writeFileSync(path.join(root,scene),`%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &1000
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 1001}
  - component: {fileID: 1002}
  m_Layer: 0
  m_Name: PARKOUR TAG ARENA
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1001
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1000}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: 0}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
--- !u!114 &1002
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1000}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: ${guid('Assets/_Project/Scripts/Arena/ArenaGame.cs')}, type: 3}
  m_Name: 
  m_EditorClassIdentifier: ParkourTag.Arena::ParkourTag.Arena.ArenaGame
  Settings: {fileID: 11400000, guid: ${guid(settings)}, type: 2}
  Movement: {fileID: 11400000, guid: ${guid('Assets/_Project/Settings/MovementSettings.asset')}, type: 2}
  Simulation: {fileID: 11400000, guid: ${guid('Assets/_Project/Settings/SimulationSettings.asset')}, type: 2}
  Map: {fileID: 0}
  MapChoice: 0
  Mode: 0
--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {fileID: 1001}
`);
const sceneGuid=guid(scene);guid('Assets/_Project/Scenes/Imported/gamer 2.unity');
fs.writeFileSync(path.join(root,'ProjectSettings/EditorBuildSettings.asset'),`%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
  - enabled: 1
    path: ${scene}
    guid: ${sceneGuid}
  m_configObjects: {}
`);
console.log('Prepared TagArena scene, settings and stable Unity metadata.');
