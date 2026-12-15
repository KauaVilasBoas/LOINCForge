# Changelog

## [0.2.0](https://github.com/KauaVilasBoas/LOINCForge/compare/v0.1.0...v0.2.0) (2026-12-15)


### Features

* **core:** add ServiceDefaults with OpenTelemetry and health checks to the Api ([f306b83](https://github.com/KauaVilasBoas/LOINCForge/commit/f306b8324263bff7419e55502d659a650f89c59f))
* **infra:** add the Aspire AppHost with PostgreSQL, RabbitMQ and Keycloak ([e913d97](https://github.com/KauaVilasBoas/LOINCForge/commit/e913d97e94321514de2890f75dc26b2c9b6dcd15))


### Bug Fixes

* **infra:** keep sampled statements out of the log too ([b0797a8](https://github.com/KauaVilasBoas/LOINCForge/commit/b0797a814a40f127025456210c55f7fc1fb03bb6))
* **infra:** log no bootstrap statement whatever the server logs ([f8ad808](https://github.com/KauaVilasBoas/LOINCForge/commit/f8ad808b23a461714099e162d6121776fb838642))

## 0.1.0 (2026-12-15)


### Features

* **ai:** internal-only FastAPI app behind the internal token ([20f078f](https://github.com/KauaVilasBoas/LOINCForge/commit/20f078f06106105e006e8e0812562c0caccd5425))
* **core:** add Result and Error for expected failures ([50dc913](https://github.com/KauaVilasBoas/LOINCForge/commit/50dc91399a9bfdb88bc294da69179f1352a05112))
* **core:** add the CQRS dispatcher with logging and validation behaviors ([bf782e0](https://github.com/KauaVilasBoas/LOINCForge/commit/bf782e0acc85c87221438d7269a2c5424e2ebbf7))
* **core:** add the Domain, Application, Infrastructure and Api layers with architecture tests ([9998e71](https://github.com/KauaVilasBoas/LOINCForge/commit/9998e7126cbb69d1723cdd0e3d5d7b0bc02f2880))


### Bug Fixes

* **ai:** ignore unknown keys in the dotenv file ([f299955](https://github.com/KauaVilasBoas/LOINCForge/commit/f2999552c4f09c4ab7dcc369660eb6fecd200d54))
* **ai:** read the dotenv file from src/ai whatever the working directory ([929b3ba](https://github.com/KauaVilasBoas/LOINCForge/commit/929b3bacd2ee4198f6bbbf76f621a1cf5208e026))
* **ai:** require an internal token of visible ASCII characters ([efb0691](https://github.com/KauaVilasBoas/LOINCForge/commit/efb0691c55af6008dd138b5aa72f0b6d0d99955d))
* **claude:** cite only documented rules in the reviewers ([04da04e](https://github.com/KauaVilasBoas/LOINCForge/commit/04da04e3131abfd467153cb3dc4af41500c320fe))
* **claude:** format files with the tools of the worktree that holds them ([4162e81](https://github.com/KauaVilasBoas/LOINCForge/commit/4162e819cf3f481472a3117b2fb02aa0c26effb0))
* **claude:** format only files of this repository's worktrees ([1ec8a2d](https://github.com/KauaVilasBoas/LOINCForge/commit/1ec8a2d1be46db39dac18460c08bd2c3a423190c))
* **claude:** give reviewers the diff as a patch, not the working tree ([1350d7f](https://github.com/KauaVilasBoas/LOINCForge/commit/1350d7f829e31f259bfb7fb10245700c926c8034))
* **claude:** resolve a HEAD refspec to the current branch in the push guard ([6c28a6b](https://github.com/KauaVilasBoas/LOINCForge/commit/6c28a6bb0861bde08f67c47dca1a07a277aa4815))
* **claude:** resolve a HEAD refspec to the current branch in the push guard ([4f8e22b](https://github.com/KauaVilasBoas/LOINCForge/commit/4f8e22b532c10655e9097ba5d977e4720abd4c0f))
* **claude:** tie each reviewer verdict to the finding severity ([fda9186](https://github.com/KauaVilasBoas/LOINCForge/commit/fda91868304e95a73b8026891da835554c12455e))
* **claude:** widen implementing agents to their CI workflow and require evals ([d185808](https://github.com/KauaVilasBoas/LOINCForge/commit/d185808ccb4e0a33bf1eaccb14534b78cd657446))
* **core:** register each dispatcher service once and key wrappers by result type ([687d83b](https://github.com/KauaVilasBoas/LOINCForge/commit/687d83ba096d24ef29bdf0b18d3ae924a32c9065))
