// SPDX-License-Identifier: GPL-3.0-only
import {readFileSync, writeFileSync} from 'node:fs';
import {gzipSync} from 'node:zlib';
import {fileURLToPath} from 'node:url';

const version = "0.1.0";
const guid = n => '5ea75257-aa27-4df9-83d0-' + String(n).padStart(12, '0');
const queue = guid(1);
const sources = ['Gameplay', 'Playlist'];
const client = i => guid(i * 100 + 2);
const group = 'RockList Automations';

export function source(name) {
  return readFileSync(new URL('./src/' + name + '.cs', import.meta.url), 'utf8')
    .replaceAll('__VERSION__', version);
}

function receiver(name, i) {
  const id = n => guid(i * 100 + n);
  return {
    id: id(10), name: group + ' - ' + name, group, queue, enabled: true,
    excludeFromHistory: true, excludeFromPending: true, alwaysRun: false,
    concurrent: false, randomAction: false, collapsedGroups: [],
    triggers: [803, 804, 805].map((type, index) => ({
      id: id(20 + index), type, enabled: true, exclusions: [], clientId: client(i)
    })),
    subActions: [{
      id: id(11), name: 'RockList ' + name, type: 99999, description: '',
      enabled: true, parentId: null, weight: 1, index: 0, precompile: true,
      delayStart: false, saveResultToVariable: false, saveToVariable: null,
      references: ['mscorlib','System','System.Core','System.Web.Extensions']
        .map(lib => 'C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319\\' + lib + '.dll'),
      byteCode: Buffer.from(source(name)).toString('base64')
    }]
  };
}

export function build() {
  const payload = {
    version: 24, exportedFrom: '1.0.7', minimumVersion: '1.0.7',
    meta: { name: group, author: 'RockList', version,
      description: 'Connect RockList Gameplay or RockList Playlist under Custom WebSocket Clients.',
      autoRunAction: null, minimumVersion: null },
    data: {
      actions: sources.map(receiver),
      queues: [{id: queue, name: group, blocking: true}],
      websocketClients: sources.map((name,i) => ({
        id: client(i), name: 'RockList ' + name,
        // Inert placeholders. Each user pairs only the sources they want.
        endpoint: 'ws://127.0.0.1:1/' + name.toLowerCase(),
        autoConnect: false, reconnectOnDisconnect: true,
        retryInterval: 5, enableCompression: false
      })),
      websocketServers: [], commands: [], timers: []
    }
  };
  return Buffer.concat([Buffer.from('SBAE'), gzipSync(JSON.stringify(payload))]).toString('base64');
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  writeFileSync(new URL('RockList.sb',import.meta.url),build());
}
