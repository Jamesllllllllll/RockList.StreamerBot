// SPDX-License-Identifier: GPL-3.0-only
import {readFileSync, writeFileSync} from 'node:fs';
import {gzipSync} from 'node:zlib';
import {fileURLToPath} from 'node:url';

const version = "2.0.0";
const guid = n => '5ea75257-aa27-4df9-83d0-' + String(n).padStart(12, '0');
const queue = guid(1);
const sources = ['Gameplay', 'Playlist'];
const client = i => guid(i * 100 + 2);
const group = 'RockList Automations';

export function source(name) {
  return readFileSync(new URL('./src/' + name + '.cs', import.meta.url), 'utf8')
    .replaceAll('\r\n', '\n')
    .replaceAll('__VERSION__', version);
}

function action({id, name, queue, triggers, code, inlineId, inlineName = name, draw = false, precompile = false}) {
  return {
    id, name, group, queue, enabled: true,
    excludeFromHistory: true, excludeFromPending: true, alwaysRun: false,
    concurrent: false, randomAction: false, collapsedGroups: [], triggers,
    subActions: [{
      id: inlineId, name: inlineName, type: 99999, description: '',
      enabled: true, parentId: null, weight: 1, index: 0, precompile,
      delayStart: false, saveResultToVariable: false, saveToVariable: null,
      references: ['mscorlib','System','System.Core','System.Web.Extensions', ...(draw ? ['System.Drawing'] : [])]
        .map(lib => 'C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319\\' + lib + '.dll'),
      byteCode: Buffer.from(code).toString('base64')
    }]
  };
}

function receiver(name, i) {
  const id = n => guid(i * 100 + n);
  return action({
    id: id(10), name: group + ' - ' + name, queue,
    inlineId:id(11), inlineName:'RockList ' + name, precompile:true, code:source(name),
    triggers: [803, 804, 805].map((type, index) => ({
      id: id(20 + index), type, enabled: true, exclusions: [], clientId: client(i)
    }))
  });
}

// Stream Deck 1.x bindings and existing OBS timers refer to these IDs.
const deckId = n => '695c32ad-762a-4d2f-a681-' + String(n).padStart(12, '0');
const deckQueue = deckId(1);
const timerId = deckId(3);
const {labels, colors} = JSON.parse(readFileSync(new URL('src/keys.json', import.meta.url)));
const face = source('KeyFace').replace('__DEFAULT_COLORS__', JSON.stringify(colors).replaceAll('"', '""'));

function deckAction(n, title, file, triggers = [], draw = false) {
  const name = 'RockList - ' + title;
  const code = (n === 50 ? '#define MARK_PLAYED\n' : '') + source(file)
    .replace('__KEY_LABELS__', () => Object.entries(labels)
      .map(([key, label]) => '{ ' + JSON.stringify(key) + ', ' + JSON.stringify(label) + ' }').join(', '))
    + (draw ? '\n' + face : '');
  return action({
    id:deckId(n), name, queue:deckQueue, inlineId:deckId(n+1), code, draw,
    triggers:triggers.map((trigger,index) => ({
      id:deckId(n+2+index), enabled:true, exclusions:[], ...trigger
    }))
  });
}

function deckActions() {
  return [
    deckAction(10, 'Receive live updates', 'Receive', [
      ...[803,804,805].map(type => ({type, clientId:client(1)})), {type:17002}
    ]),
    deckAction(20, 'Follow OBS output', 'FollowObs', [{type:701, timerId}]),
    deckAction(30, 'Draw Next key', 'RenderNext', [], true),
    deckAction(40, 'Next key', 'PressNext'),
    deckAction(50, 'Mark played key', 'PressNext'),
    // Old Requests buttons point to per-account actions. Leave those intact.
    // New Requests buttons use the same action as every other preset.
    deckAction(70, 'Stream Deck keys', 'PlaylistKeys'),
    deckAction(80, 'Draw playlist keys', 'DrawPlaylistKeys', [], true)
  ];
}

export function build() {
  const payload = {
    version: 24, exportedFrom: '1.0.7', minimumVersion: '1.0.7',
    meta: { name: 'RockList', author: 'RockList', version,
      description: 'Gameplay triggers, playlist automations and Stream Deck keys. Keep paired clients when updating.',
      autoRunAction: null, minimumVersion: null },
    data: {
      actions: [...sources.map(receiver), ...deckActions()],
      queues: [
        {id: queue, name: group, blocking: true},
        {id: deckQueue, name: 'RockList live updates', blocking: true}
      ],
      websocketClients: sources.map((name,i) => ({
        id: client(i), name: 'RockList ' + name,
        // Inert placeholders. Each user pairs only the sources they want.
        endpoint: 'ws://127.0.0.1:1/' + name.toLowerCase(),
        autoConnect: false, reconnectOnDisconnect: true,
        retryInterval: 5, enableCompression: false
      })),
      websocketServers: [], commands: [], timers: [{
        id:timerId, name:'RockList live connection', enabled:false, repeat:true,
        interval:5, randomInterval:false, upperInterval:0, lines:0, counter:0
      }]
    }
  };
  return Buffer.concat([Buffer.from('SBAE'), gzipSync(JSON.stringify(payload))]).toString('base64');
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  writeFileSync(new URL('RockList.sb',import.meta.url),build());
}
