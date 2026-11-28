# ADR 0001 — ASP.NET Core MVC (.NET 10) com Clean Architecture

- **Status**: aceita
- **Data**: 27/11/2026

## Contexto
O time domina C#, ASP.NET Core e SQL Server e já usa Clean Architecture e o Notification Pattern em outros projetos. O produto precisa de um painel administrativo e de uma página pública de agendamento, as duas server-side e com SEO razoável na página pública. O time é pequeno, então separar front e back em dois deploys traria custo sem ganho claro agora.

## Decisão
- Monólito modular em **ASP.NET Core MVC sobre .NET 10 (LTS)**, com Razor Views e JavaScript leve (htmx ou Alpine.js para interações pontuais, como a grade da agenda).
- Camadas **Domain, Application, Infrastructure e Web**, com dependência apontando sempre para o Domain.
- **Notification Pattern** para regras de negócio; exceções só para falhas de infraestrutura e violações de segurança.
- Testes: xUnit (unitários e integração com Testcontainers) e **Playwright .NET com NUnit** para E2E.

## Consequências
- Um deploy só, simples de operar e barato de hospedar.
- A agenda com arrastar e soltar vai exigir um componente JavaScript mais rico (P1). Dá para isolar numa view com uma biblioteca de calendário sem trocar a stack.
- Se um dia houver app nativo, a Application já isolada permite expor uma API sem reescrever as regras.

## Alternativas consideradas
- **API + SPA (React/Next)**: mais flexível para app, mas dobra o esforço agora.
- **Blazor**: produtivo para quem é de C#, mas o MVC é mais leve para a página pública e mais conhecido pelo time.
