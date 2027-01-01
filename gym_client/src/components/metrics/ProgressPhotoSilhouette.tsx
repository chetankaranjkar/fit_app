export function ProgressPhotoSilhouette({ angle }: { angle: string }) {
  const side = angle === 'LeftSide' || angle === 'RightSide' || angle === 'Side'
  return (
    <svg
      viewBox="0 0 120 220"
      className="pointer-events-none absolute inset-0 m-auto h-[88%] w-auto text-white/55"
      aria-hidden="true"
    >
      {side ? (
        <path
          fill="none"
          stroke="currentColor"
          strokeWidth="2.2"
          d="M62 18c8 0 14 7 14 15 0 7-4 12-9 14 10 4 16 14 16 28v18c0 8-3 14-8 18l4 46c1 10-2 18-8 22l-2 22H52l1-22c-6-4-8-12-7-22l5-46c-6-4-9-11-9-19V75c0-14 7-24 18-28-5-2-8-7-8-14 0-8 6-15 10-15z"
        />
      ) : (
        <path
          fill="none"
          stroke="currentColor"
          strokeWidth="2.2"
          d="M60 16c9 0 16 8 16 17 0 7-4 13-10 15 12 3 22 14 22 30v16c0 7-3 13-8 17l3 18c8 4 12 12 12 22v28c0 8-4 14-10 16l-2 24H37l-2-24c-6-2-10-8-10-16v-28c0-10 4-18 12-22l3-18c-5-4-8-10-8-17V78c0-16 10-27 22-30-6-2-10-8-10-15 0-9 7-17 16-17z"
        />
      )}
    </svg>
  )
}
