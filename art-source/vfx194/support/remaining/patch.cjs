'use strict';
// Source composition hooks for the one existing Support ordinary lifecycle.
const fs=require('node:fs'),path=require('node:path');
function ownersSource(){return fs.readFileSync(path.join(__dirname,'owners.js'),'utf8');}
module.exports={compile:require('./compile.cjs').compile,ownersSource};
