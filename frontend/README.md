# VueHome Frontend

메인 홈페이지가 표시되는 최소한의 Vue 3 + Vite 프로젝트입니다. 백엔드는 추후 연동 예정입니다.

## 요구사항

- Node.js 18 이상 (권장)
- 패키지 매니저: `npm` 또는 `pnpm`/`yarn`

## 시작하기

1) 의존성 설치

```bash
npm install
# 또는
pnpm install
```

2) 개발 서버 실행

```bash
npm run dev
```

브라우저에서 다음 주소로 접속하면 메인 홈이 보입니다.

- 같은 PC: `http://localhost:5173`
- 다른 기기(휴대폰/다른 PC): `http://<이_기기의_IP>:5173`

IP 확인 방법(리눅스/Raspberry Pi 예시): `hostname -I` 또는 `ip addr`

3) 프로덕션 빌드

```bash
npm run build
npm run preview
```

## 구조

- `index.html`: 앱 진입점
- `src/main.js`: 앱 부트스트랩 및 라우터 연결
- `src/App.vue`: 기본 레이아웃(헤더/본문/푸터)
- `src/router/index.js`: 라우트 정의 (기본 홈)
- `src/pages/Home.vue`: 메인 홈 페이지

## 추후 연동 포인트

- API 클라이언트 추가 (`fetch` 또는 `axios`) 및 `.env` 기반 서버 URL 구성
- 인증/인가 라우트 가드
- 전역 상태 관리(Pinia 등) 도입
