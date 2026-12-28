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
const {data}=JSON.parse(gunzipSync(bytes.subarray(4)));
assert.equal(data.actions.length,2);
assert.equal(data.websocketClients.length,2);
assert.equal(data.queues[0].blocking,true);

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
  copyFileSync(new URL('Harness.cs',import.meta.url),join(dir,'Harness.cs'));
  writeFileSync(join(dir,'Harness.csproj'),`<Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup>
  </Project>`);
  const run=spawnSync('dotnet',['run','-p:NuGetAudit=false'],{cwd:dir,stdio:'inherit'});
  if(run.error) throw run.error;
  assert.equal(run.status,0);
} finally { rmSync(dir,{force:true,recursive:true}); }
