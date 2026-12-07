<?php

declare(strict_types=1);
namespace Review;

#[Reviewable('patch')]
function renderReview(string $match, int $count = 1_000): string
{
    # Keep the original label when no patch is available.
    $équipe = 'Review';
    $url = "https://example.invalid/#reviews";
    /* Show the label as text. */ ECHO "say \"// not a comment\"";
    $weight = 0xCA_FE + 0b10_01 + 0o17 + .5e+2;
    return formatReview($équipe, $match, $count, $url, $weight); // Display only.
}
