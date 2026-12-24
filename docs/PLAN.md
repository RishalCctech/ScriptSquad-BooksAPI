# Books API: project plan

- **Part A (phases 0–5)** is what we were told to build: a REST API, Bruno tests and three kinds of login.
- **Part B (phases 6–11)** is what we add to learn DevOps: package it, test it automatically, put it on AWS, and watch it run.

```
Developer → GitHub pull request → GitHub Actions (build, test, Bruno)
                                        │ merge to main
                                        ▼
                         ECR (stores images) → EC2 (runs the API) → CloudWatch (logs)
                                                     ▲
                                              Bruno tests the live URL
```

## 1. Stack

| Need | We use | Why |
|---|---|---|
| API | C#, ASP.NET Core controllers on .NET 10 | Installed already; long-term support version, unlike .NET 11 |
| Database | SQLite with EF Core | One file, no database server to run |
| Unit/integration tests | xUnit | Standard for .NET; runs without starting a server |
| API tests | Bruno app + Bruno CLI | Required; tests are text files, so they live in Git |
| OAuth2 server | Keycloak 26 in Docker | Real identity server, free, runs locally |
| Containers | Docker + Docker Compose | Same package runs on a laptop, in CI and on AWS |
| CI/CD | GitHub Actions | Built into GitHub |
| Image storage | AWS ECR | Private, and EC2 can pull using its own role |
| Server | AWS EC2 `t3.micro`, Mumbai (`ap-south-1`) | Simplest way to learn servers and networking |
| Infrastructure | Terraform | We already have EC2 and ECR modules; one command removes everything |
| Logs and alarms | CloudWatch | Built into AWS |

### Decisions that affect several phases

1. **Reading is public, changing needs login.** `GET` is open. `POST`, `PUT` and `DELETE` need login from phase 3 onwards.
2. **All three logins work together.** The API accepts a session cookie, our own JWT, or a Keycloak token. Adding one never breaks another.
3. **Keycloak stays on our laptops and in CI, not on AWS.** It needs much more memory than a `t3.micro` has, and by default it refuses plain HTTP from public addresses. On AWS, Bruno runs everything except the OAuth2 folder.
4. **No SSH.** We connect and deploy through AWS SSM, so port 22 stays closed. The roadmap suggests SSH from our own IP, but GitHub's servers change IP, so SSM suits CD better.
5. **No AWS keys in GitHub.** GitHub Actions gets short-lived access through OIDC.
6. **The repo is public.** Passwords, `JWT_SECRET` and Terraform state never go in it.

### Folders

```
src/BooksApi/          the API, in layers: Controllers → Services → Repositories → Data
tests/BooksApi.Tests/  xUnit tests
bruno/                 Bruno collection and environments (local, ci, aws)
keycloak/              realm file loaded at startup
infra/                 Terraform
.github/workflows/     ci.yml, cd.yml
docs/                  this plan, diagram, comparison slide
Dockerfile, .dockerignore, compose.yml, .env.example
```

## 2. How we work

- One branch and one pull request per phase, for example `phase-1/books-crud`. Nobody pushes straight to `main`.
- A phase is finished only when its "Done when" checks pass.
- After each phase we get a simple-words explanation with likely questions and answers.
- One person leads API, Docker and deployment; the other leads Bruno, login and CI. Swap after phase 7, because both must be able to explain everything.

---

# Part A: required

## Phase 0: Setup and Git

**Goal:** a clean project that starts, with safe Git rules.

**Steps**
1. Extend `.gitignore` to cover .NET, secrets, databases and Terraform state.
2. Create the solution, the API project and the test project.
3. Pin the .NET version with `global.json`, because .NET 11 is also installed.
4. Update the README with how to run it.
5. Check the rules on `main`. Already active: pull request required, no force push, no deletion. Zero approvals are required today; decide whether to require one.

**Done when:** `dotnet run` starts the API, `dotnet test` passes, and a direct push to `main` is refused.

**Be ready to answer:** Why branches and pull requests? What belongs in `.gitignore`?

## Phase 1: Books CRUD

**Goal:** create, read, update and delete books.

| Method | Path | Success | Errors |
|---|---|---|---|
| GET | `/v1/books` | 200 | |
| GET | `/v1/books/{id}` | 200 | 404 |
| POST | `/v1/books` | 201 + `Location` header | 400 |
| PUT | `/v1/books/{id}` | 200 | 400, 404 |
| DELETE | `/v1/books/{id}` | 204 | 404 |
| GET | `/health` | 200 | 503 if the database is unreachable |

**Steps**
1. Book has `id`, `title`, `author`, `isbn`, `publishedYear`.
2. Save to SQLite with EF Core, with migrations to create the table.
3. Validate input: title and author are required, and the year must be sensible.
4. Return every error in one format, the standard `ProblemDetails` JSON.
5. Read `PORT`, `DB_PATH` and later `JWT_SECRET` from environment variables. Write logs to stdout.
6. Write xUnit tests for each success and error in the table.

**Done when:** every row in the table behaves as written, and books survive a restart.

**Be ready to answer:** Why 201 and not 200? PUT vs POST? Why settings in environment variables? Why `/v1`?

## Phase 2: Bruno

**Goal:** repeatable API tests saved in Git.

**Steps**
1. Install the Bruno CLI, pinned to one version.
2. Create the collection with folders `health` and `books`.
3. Create the `local` environment with `baseUrl`.
4. Run in order: create, read, update, delete, then read again and expect 404. Save the new book's id in a variable.
5. Check status codes and important body fields, including the 400 and 404 cases.

**Done when:** `bru run --env local` is all green twice in a row, showing the tests clean up after themselves.

**Be ready to answer:** Why Bruno over Postman? What is an assertion? Why are there environments?

## Phase 3: Session login

**Goal:** log in with a cookie. The server recognises you by it.

**Steps**
1. Add `POST /v1/auth/session/login` and `POST /v1/auth/session/logout`.
2. Take the demo user from environment variables, and store only a password hash.
3. Set the cookie `HttpOnly` (JavaScript can't read it) and `SameSite=Strict` (other sites can't use it).
4. Keep the session on the server, so logout really ends it.
5. Protect `POST`, `PUT` and `DELETE`. Return 401, not a redirect to a login page.
6. Update the phase 2 Bruno tests to log in first.

**Done when:** creating a book gives 401 before login, 201 after login, and 401 again after logout. A wrong password gives 401.

**Be ready to answer:** Where is the session stored? What happens on logout? 401 vs 403?

## Phase 4: JWT login

**Goal:** log in once, get a signed token, send it with each request.

**Steps**
1. Add `POST /v1/auth/token`, which returns a token that expires after 15 minutes.
2. Sign it with `JWT_SECRET`. The API refuses to start if the secret is missing or too short.
3. Check signature, expiry, issuer and audience.
4. Add a Bruno script that saves the token to a variable.
5. Test a missing, a changed and an expired token. A short lifetime setting in tests avoids waiting 15 minutes.

**Done when:** a valid token gives 201; missing, changed and expired tokens each give 401.

**Be ready to answer:** What are the three parts of a JWT? Is it encrypted? (No, only signed.) How do you log out a JWT?

## Phase 5: OAuth2 with Keycloak

**Goal:** a separate, trusted server issues tokens and our API only checks them.

**Steps**
1. Run Keycloak in Docker and load the realm from a file, so setup is not manual clicking.
2. Create a client that uses the *client credentials* flow (one program logging in to another; no human). Its secret comes from `.env`.
3. Make the API verify Keycloak tokens with Keycloak's public keys, plus issuer and audience.
4. Add a Bruno folder `oauth2` that gets a token and creates a book.

**Watch out:** Keycloak does not put our API in the token's audience by default. The realm file must add it.

**Done when:** Keycloak's token gives 201, a token for a different audience gives 401, and phases 3 and 4 still pass.

**Be ready to answer:** Why not build our own login? What does Keycloak do? What is client credentials?

## ✅ Safe point

Finish the README, the architecture diagram and this comparison slide. We can then present even if Part B is incomplete.

| | Session | JWT | OAuth2 |
|---|---|---|---|
| Who checks the password or secret | Our API | Our API | Keycloak |
| What the client sends | Cookie | Token | Token |
| Does the server remember you | Yes | No | No |
| Cancel immediately | Easy | Hard | Hard, so tokens are short-lived |
| Good for | Websites | APIs and mobile apps | Many apps sharing one login |

---

# Part B: DevOps additions

## Phase 6: Docker

**Goal:** one package that runs the same everywhere.

**Steps**
1. Write a multi-stage `Dockerfile`: build with the large SDK image, ship only the small runtime image. Record both sizes for the demo.
2. Run as a non-root user.
3. Add `.dockerignore` so `.git`, `bin` and `.env` stay out.
4. Write `compose.yml` for API + Keycloak, with health checks and a volume for the SQLite file.
5. Run Bruno against the containers.

**Watch out**
- The non-root user needs write permission on the database volume.
- Our laptop calls Keycloak `localhost`, but the API container calls it `keycloak`. The token's issuer must still match what the API expects.

**Done when:** `docker compose up` starts both, Bruno is green, the container is not running as root, and books survive `docker compose down` and `up`.

**Be ready to answer:** Image vs container? Why multi-stage? Why not root? What is a volume?

## Phase 7: CI

**Goal:** every pull request is checked automatically.

**Steps**
1. `ci.yml` runs on each pull request and on `main`.
2. Job one: restore, check formatting, build, run xUnit.
3. Job two, in parallel: build the image, start Compose, wait for health, run `bru run --env ci`.
4. Save the Bruno report as an artifact. Print container logs on failure.
5. Create random secrets inside the run, so nothing needs storing.
6. Make both jobs required checks on `main`. **RishalCctech must do this**, because it needs repo admin access.
7. Break a test on purpose, screenshot the blocked merge, then fix it. This is our demo's failure story.

**Done when:** a pull request with a failing test cannot be merged, and a fixed one can.

**Be ready to answer:** What is CI? What happens on failure? Why run Bruno as well as unit tests?

## Phase 8: AWS

**Goal:** the API is live on the internet.

**Steps**
1. Copy our existing EC2 and ECR Terraform modules into `infra/`.
2. Create the ECR repository and push the first image by hand, so we understand each step before automating it.
3. Extend the EC2 module: permission to pull from ECR and to read our one secret, and a startup script that installs Docker.
4. Store `JWT_SECRET` and the demo password hash in SSM Parameter Store as encrypted values. Create them outside Terraform, so they don't end up in its state file.
5. Open only the API port. Keep port 22 closed.
6. Add the Bruno `aws` environment and run it without the `oauth2` folder.

**Watch out**
- This is plain HTTP, so passwords and tokens are not encrypted in transit. Use demo users only and remove it after the demo. A real system needs HTTPS.
- The public IP changes if the server is stopped and started.
- We run `terraform plan` and review it before every `apply`, because this costs money.

**Done when:** Bruno is green against the live URL from our laptop.

**Be ready to answer:** What is a security group? Why ECR? How does EC2 get the secret? Why is Keycloak not there?

## Phase 9: CD

**Goal:** merging to `main` puts the new version live, and we can go back.

**Steps**
1. Let GitHub Actions use AWS through OIDC, limited to this repo's `main` branch and to only the permissions it needs.
2. `cd.yml` runs after CI passes on `main`: build, tag with the commit id (`books-api:abc123`), push to ECR, deploy through SSM.
3. Never deploy `latest`, because it doesn't say which version is running.
4. Check `/health` after deploying, then run Bruno. If either fails, start the previous version again.
5. Add a manual "Run workflow" button that takes an old tag, for rollback.
6. Show the running commit id in `/health`.

**Watch out:** rollback restores the code, not the database. Keep database changes compatible with the previous version.

**Done when:** a merge reaches the live URL with no manual step, and we have restored an older version and seen its commit id in `/health`.

**Be ready to answer:** CI vs CD? How do you roll back? Why not `latest`? Is there downtime? (Yes, a few seconds, because there is one server.)

## Phase 10: Monitoring

**Goal:** know what the API is doing and when it breaks.

**Steps**
1. Send container logs to CloudWatch Logs and delete them after 7 days.
2. Check `/health` every minute and raise an email alarm when it fails.
3. Run the container with `--restart unless-stopped`.
4. Failure drill: crash the API process inside the container and watch it restart. `docker stop` or `docker kill` won't show this, because Docker treats those as deliberate.
5. Second drill: stop the container and confirm that the alarm email arrives.
6. Write down what production would still need: HTTPS, CORS rules and rate limiting.

**Done when:** we can find one request in CloudWatch, the crashed API comes back by itself, and the alarm email arrives.

**Be ready to answer:** How do you know it is down? Logs vs metrics? What happens if the whole server fails?

## Phase 11: Demo and clean-up

**Goal:** present confidently, then leave nothing running.

**Steps**
1. Finish the diagram, README and a "what broke and how we fixed it" slide.
2. Rehearse: architecture (5 min), live demo (15–20 min), lessons (5 min), questions.
3. Live demo order: green Bruno run → session → JWT → OAuth2 locally → one 401 → trigger the pipeline → live URL → rollback.
4. Record a backup video in case the network fails.
5. After the demo, run `terraform destroy`, delete the SSM parameters, and check the AWS console for leftovers.

**Done when:** both of us can present every part, and AWS has no project resources left.

---

## If time runs short

Finish Part A first. Then the shortest complete DevOps story is 6 (Docker) → 7 (CI) → 8 (EC2). Phases 9 and 10 come after that.
