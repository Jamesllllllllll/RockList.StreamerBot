import assert from 'node:assert/strict';
import {readFileSync, writeFileSync, mkdtempSync, rmSync, copyFileSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {spawnSync} from 'node:child_process';
import {gunzipSync} from 'node:zlib';
import {build,source} from '../build.mjs';

const bytes = Buffer.from(readFileSync(new URL('../RockList.sb', import.meta.url),'utf8'),'base64');
assert.deepEqual(gunzipSync(bytes.subarray(4)), gunzipSync(Buffer.from(build(),'base64').subarray(4)), 'Rebuild RockList.sb before testing');
assert.equal(bytes.subarray(0,4).toString(),'SBAE');
const {data,meta}=JSON.parse(gunzipSync(bytes.subarray(4)));
assert.equal(data.actions.length,9);
assert.equal(data.websocketClients.length,2);
assert.equal(data.queues[0].blocking,true);

assert.equal(meta.name,'RockList');
assert.equal(meta.version,'2.0.0');
assert.equal(data.timers.length,1);
assert.equal(data.timers[0].enabled,false);
const deck = n => '695c32ad-762a-4d2f-a681-' + String(n).padStart(12,'0');
const auto = n => '5ea75257-aa27-4df9-83d0-' + String(n).padStart(12,'0');
const codes = data.actions.map(a=>Buffer.from(a.subActions[0].byteCode,'base64').toString());
assert.deepEqual(data.actions.map(a=>a.id),[auto(10),auto(110),...[10,20,30,40,50,70,80].map(deck)]);
assert.deepEqual(data.websocketClients.map(c=>c.id),[auto(2),auto(102)]);
assert.deepEqual(data.actions[2].triggers.map(t=>t.clientId),[auto(102),auto(102),auto(102),undefined]);
assert.equal(data.actions[3].triggers[0].timerId,data.timers[0].id);
assert.equal(data.actions[7].name,'RockList - Stream Deck keys');
assert.match(codes[0],/2\.0\.0/);
assert.doesNotMatch(codes.join(''),/__\w+__|wss?:\/\//);
assert.equal(new Set(data.actions.map(a=>a.name)).size,9);
for(const action of data.actions) assert.ok(data.queues.some(q=>q.id===action.queue));

// Simulate overwriting by ID while excluding paired clients. Import twice to
// check idempotency. Existing request keys and custom actions stay separate.
for (const profile of ['new','deck','automations','both']) {
  const old = profile==='deck'||profile==='both';
  const paired = profile==='automations'||profile==='both';
  const actions = new Map([['custom','RockList.TunerEntered']]);
  if(old) {
    for(const id of [10,20,30,40,50,70,80]) actions.set(deck(id),'old');
    actions.set('account-id','requests');
  }
  const clients = new Map();
  if(old) clients.set(deck(2),'disconnected');
  if(paired) {
    for(const id of [10,110]) actions.set(auto(id),'old');
    for(const id of [2,102]) clients.set(auto(id),'paired');
  }
  for(let i=0;i<2;i++) {
    for(const action of data.actions) actions.set(action.id,action.name);
    for(const c of data.websocketClients) if(!clients.has(c.id)) clients.set(c.id,c.endpoint);
  }
  assert.equal(actions.size,old?11:10);
  assert.equal(actions.get('custom'),'RockList.TunerEntered');
  if(old) assert.equal(actions.get('account-id'),'requests');
  for(const c of data.websocketClients) assert.equal(clients.get(c.id),paired?'paired':c.endpoint);
}

const dir=mkdtempSync(join(tmpdir(),'rocklist-test-'));
try {
  for(const [index,name] of ['Gameplay','Playlist'].entries()) {
    const client=data.websocketClients[index];
    assert.equal(client.autoConnect,false);
    assert.equal(client.endpoint,'ws://127.0.0.1:1/'+name.toLowerCase());
    const action=data.actions[index];
    assert.equal(action.queue,data.queues[0].id);
    assert.deepEqual(action.triggers.map(t=>t.type),[803,804,805]);
    assert.ok(action.triggers.every(t=>t.clientId===client.id));
    const code=Buffer.from(action.subActions[0].byteCode,'base64').toString();
    assert.equal(code,source(name));
    assert.equal(action.subActions[0].precompile,true);
    writeFileSync(join(dir,name+'.cs'),code.replace('class CPHInline','class '+name+' : Host'));
  }
  if(process.platform==='win32') {
    // Compile the exact inline code with .NET Framework's serializer and GDI+.
    const native = codes.slice(2).map((code,i) => {
      const name = 'Deck'+i;
      const file = name+'.cs';
      writeFileSync(join(dir,file),code.replace('class CPHInline','class '+name+' : FakeHost')
        .replaceAll('RockList.KeyFace','Face'+i+'.KeyFace').replace('namespace RockList','namespace Face'+i)
        .replace('WebRequest.Create(url)','FakeHost.NoNetwork(url)'));
      return file;
    });
    copyFileSync(new URL('DeckHarness.cs',import.meta.url),join(dir,'Windows.test'));
    const compiler = join(process.env.WINDIR,'Microsoft.NET','Framework64','v4.0.30319','csc.exe');
    const options = {cwd:dir,stdio:'inherit'};
    const compile = spawnSync(compiler,['/nologo','/codepage:65001','/out:Deck.exe',
      '/r:System.Web.Extensions.dll','/r:System.Drawing.dll','Windows.test',...native],options);
    assert.equal(compile.status,0);
    assert.equal(spawnSync(join(dir,'Deck.exe'),[],options).status,0);
    for(const file of native) rmSync(join(dir,file));
  }
  copyFileSync(new URL('Harness.cs',import.meta.url),join(dir,'Harness.cs'));
  writeFileSync(join(dir,'Harness.csproj'),`<Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup>
  </Project>`);
  const run=spawnSync('dotnet',['run','-p:NuGetAudit=false'],{cwd:dir,stdio:'inherit'});
  if(run.error) throw run.error;
  assert.equal(run.status,0);
} finally { rmSync(dir,{force:true,recursive:true}); }
