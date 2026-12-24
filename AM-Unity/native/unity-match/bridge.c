#include "pesapi.h"
#include <stdlib.h>
#include <string.h>
#ifdef _WIN32
#define EXPORT __declspec(dllexport)
#else
#define EXPORT __attribute__((visibility("default")))
#endif

typedef struct {
    struct pesapi_ffi *api;
    pesapi_env_ref ref;
    char *result;
    size_t capacity;
} MatchVM;

EXPORT MatchVM *ash_open(struct pesapi_ffi *api, pesapi_env_ref ref, int version) {
    if (!api || !ref || version != PESAPI_VERSION) return NULL;
    MatchVM *vm = calloc(1,sizeof(*vm));
    if (vm) { vm->api=api; vm->ref=ref; }
    return vm;
}
EXPORT void ash_close(MatchVM *vm) {
    if (vm) { free(vm->result); free(vm); }
}

/* The V8 scope owns local JS handles; only copied UTF-8 crosses its boundary.
   User data enters JSON.parse as a string, never as executable source. */
EXPORT int ash_run(MatchVM *vm,const char *entry,const char *utf8,int size,
                   const char **text,int *length) {
    struct pesapi_ffi *api=vm->api;
    pesapi_scope scope=api->open_scope(vm->ref);
    pesapi_env env=api->get_env_from_ref(vm->ref);
    pesapi_value result=NULL;
    if (!entry) {
        result=api->eval(env,(const uint8_t *)utf8,size,"ash-match.js");
    } else {
        pesapi_value global=api->global(env);
        pesapi_value json=api->get_property(env,global,"JSON");
        pesapi_value str=api->create_string_utf8(env,utf8,size);
        pesapi_value arg=api->call_function(env,api->get_property(env,json,"parse"),json,1,&str);
        if (!api->has_caught(scope))
            result=api->call_function(env,api->get_property(env,global,entry),global,1,&arg);
    }
    int ok=!api->has_caught(scope);
    const char *error=ok?NULL:api->get_exception_as_string(scope,1);
    size_t bytes=0;
    if (error) bytes=strlen(error);
    else if (ok && result && api->is_string(env,result))
        api->get_value_string_utf8(env,result,NULL,&bytes);
    if (vm->capacity<=bytes) {
        char *p=realloc(vm->result,bytes+1);
        if (!p) { api->close_scope(scope); *text=NULL; *length=0; return 0; }
        vm->result=p; vm->capacity=bytes+1;
    }
    if (error) memcpy(vm->result,error,bytes);
    else if(bytes) api->get_value_string_utf8(env,result,vm->result,&bytes);
    vm->result[bytes]=0;
    *text=vm->result; *length=(int)bytes;
    api->close_scope(scope);
    return ok;
}
