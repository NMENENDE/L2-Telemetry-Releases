const fs=require('fs'),vm=require('vm'),assert=require('assert/strict'),path=require('path');
for(const f of ['main.cjs','updater.cjs','live-preload.cjs','launcher-preload.cjs'])new vm.Script(fs.readFileSync(path.join('app',f),'utf8'),{filename:f});
for(const f of ['app/dashboard/index.html','app/splash.html']){const html=fs.readFileSync(f,'utf8');for(const m of html.matchAll(/<script>([\s\S]*?)<\/script>/g))new vm.Script(m[1],{filename:f});}
assert.equal(fs.existsSync('app/datos-live'),false);assert.equal(fs.existsSync('native-runtime/datos-live'),false);console.log('PASS package syntax and no player data');

const crypto=require('crypto');for(const [file,expected]of Object.entries(require('./runtime-hashes.json'))){const bytes=fs.readFileSync(file);assert.equal(bytes.length,expected.size,file+' size');assert.equal(crypto.createHash('sha256').update(bytes).digest('hex'),expected.sha256,file+' checksum');}console.log('PASS native runtime byte sizes and SHA256');
